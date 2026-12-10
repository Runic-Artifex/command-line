"""Whether the NuGet trusted-publishing key could push a release's packages (README "New NuGet package IDs").

nuget-policy.json mirrors the nuget.org trusted-publishing policy by hand: nuget.org does not publish a policy, and no
request tells whether a key may push a version that does not exist yet. publish-nuget.py runs check_push on every
package that is not published yet, in the dry run and before the first push. The lookups are read-only and keyless.
"""
import json
import re
import urllib.error
import urllib.parse
import urllib.request
from pathlib import Path

POLICY = Path(__file__).resolve().parent / 'nuget-policy.json'
SERVICE_INDEX = 'https://api.nuget.org/v3/index.json'
FLAT_CONTAINER = 'https://api.nuget.org/v3-flatcontainer'


def load_policy(path=POLICY):
    return json.loads(Path(path).read_text(encoding='utf-8'))


def glob_matches(pattern, package_id):
    """nuget.org package globs: `*` matches any run of characters, case-insensitively."""
    expression = '.*'.join(re.escape(part) for part in pattern.split('*'))
    return re.fullmatch(expression, package_id, re.IGNORECASE) is not None


def get_json(url, opener=None):
    """The JSON document at a public nuget.org URL, or None for a 404."""
    try:
        with (opener or urllib.request.urlopen)(url, timeout=30) as response:
            return json.load(response)
    except urllib.error.HTTPError as error:
        if error.code == 404:
            return None
        raise RuntimeError(f'NuGet lookup failed: HTTP {error.code} {url}') from error


def ownership(package_id, opener=None):
    """{'exists': False} for an ID nuget.org does not know; otherwise its owners, or None when the search index lists
    none of its versions, so the owners cannot be read."""
    index = get_json(SERVICE_INDEX, opener) or {}
    search = next((resource.get('@id') for resource in index.get('resources', [])
                   if str(resource.get('@type', '')).startswith('SearchQueryService')), None)
    if not isinstance(search, str):
        raise RuntimeError('The nuget.org service index has no SearchQueryService.')
    query = urllib.parse.urlencode({'q': f'packageid:{package_id}', 'prerelease': 'true', 'semVerLevel': '2.0.0', 'take': '1'})
    result = get_json(f'{search}?{query}', opener) or {}
    entry = next((value for value in result.get('data', []) if str(value.get('id', '')).lower() == package_id.lower()), None)
    if entry:
        owners = entry.get('owners') or []
        return {'exists': True, 'owners': [owners] if isinstance(owners, str) else list(owners)}
    # Search omits an ID whose versions are all unlisted; the flat container keeps them.
    versions = get_json(f'{FLAT_CONTAINER}/{package_id.lower()}/index.json', opener)
    return {'exists': True, 'owners': None} if versions is not None else {'exists': False}


def check_push(ids, policy=None, lookup=ownership, log=print):
    """Fails, naming every ID and the remedy, when the trusted-publishing key could not push one of these IDs."""
    policy = policy or load_policy()
    owner, globs = policy['owner'], policy['packageGlobs']
    problems = []
    for package_id in ids:
        glob = next((pattern for pattern in globs if glob_matches(pattern, package_id)), None)
        state = lookup(package_id)
        owners = state.get('owners')
        if not glob:
            problems.append(f"{package_id} matches none of the policy's package globs ({', '.join(globs)}).")
        if state['exists'] and owners is not None and not any(name.lower() == owner.lower() for name in owners):
            problems.append(f"{package_id} is owned on nuget.org by {', '.join(owners) or 'nobody listed'}, not by {owner}, "
                            f'so the policy cannot push it; add {owner} as an owner or choose another ID.')
        elif not state['exists'] and not policy['pushNewPackages']:
            problems.append(f'{package_id} is a new nuget.org package ID, but the policy may only push new versions of existing packages.')
        elif glob and not state['exists']:
            log(f'::notice::{package_id} is a new nuget.org package ID; the mirrored policy of {owner} covers it (glob {glob}).')
        elif glob and owners is None:
            log(f'::warning::{package_id} has no listed version on nuget.org, so its owners could not be checked.')
    if problems:
        raise RuntimeError('\n'.join([
            'The NuGet trusted-publishing key cannot push every package of this release; nothing was published.',
            *(f'- {problem}' for problem in problems),
            f'Before releasing, edit the trusted-publishing policy of {owner} on nuget.org so that it may push new packages and its '
            'package glob matches each ID, then update eng/release/nuget-policy.json to match (eng/release/README.md, '
            '"New NuGet package IDs").',
        ]))
