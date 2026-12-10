"""The NuGet trusted-publishing mirror and its pre-push check: python3 -m unittest discover -s eng/release"""
import io
import json
import re
import sys
import unittest
import urllib.error
import urllib.parse
from pathlib import Path

sys.path.insert(0, str(Path(__file__).parent))
import nuget_policy  # noqa: E402
import release  # noqa: E402

ROOT = Path(__file__).resolve().parents[2]
SEARCH = 'https://azuresearch-usnc.nuget.org/query'
# Keyless nuget.org lookups answered from fixtures, so no test reaches nuget.org.
FIXTURES = {
    'runicartifex.commandline': {'owners': ['runic-artifex']},
    'runicartifex.commandline.foreign': {'owners': ['someone-else']},
    # Search may give a single owner as a string; owners compare case-insensitively.
    'runicartifex.commandline.single': {'owners': 'Runic-Artifex'},
    'runicartifex.commandline.unlisted': {'unlisted': True},
}


def registry(requests):
    """An opener for nuget_policy that answers from FIXTURES and records each URL."""
    def opener(url, timeout=None):
        requests.append(url)
        parsed = urllib.parse.urlsplit(url)
        if url == nuget_policy.SERVICE_INDEX:
            return io.BytesIO(json.dumps({'resources': [{'@id': SEARCH, '@type': 'SearchQueryService/3.5.0'}]}).encode())
        if url.startswith(f'{SEARCH}?'):
            package_id = urllib.parse.parse_qs(parsed.query)['q'][0].removeprefix('packageid:')
            fixture = FIXTURES.get(package_id.lower())
            data = [{'id': package_id, 'owners': fixture['owners']}] if fixture and not fixture.get('unlisted') else []
            return io.BytesIO(json.dumps({'data': data}).encode())
        flat = re.fullmatch(r'/v3-flatcontainer/([^/]+)/index\.json', parsed.path)
        if parsed.hostname == 'api.nuget.org' and flat:
            if flat.group(1) in FIXTURES:
                return io.BytesIO(b'{"versions": ["0.16.0"]}')
            raise urllib.error.HTTPError(url, 404, 'Not Found', {}, io.BytesIO())
        raise AssertionError(f'Unexpected request {url}')
    return opener


def lookup(package_id):
    return nuget_policy.ownership(package_id, registry([]))


def quiet(_):
    pass


class Globs(unittest.TestCase):
    def test_package_globs_follow_nuget_org(self):
        # `*` matches any run of characters, case-insensitively; the glob covers the whole ID, and `.` is literal.
        self.assertTrue(nuget_policy.glob_matches('*', 'RunicArtifex.CommandLine'))
        self.assertTrue(nuget_policy.glob_matches('RunicArtifex.CommandLine*', 'RunicArtifex.CommandLine'))
        self.assertTrue(nuget_policy.glob_matches('RunicArtifex.CommandLine*', 'runicartifex.commandline.spectre'))
        self.assertFalse(nuget_policy.glob_matches('RunicArtifex.CommandLine*', 'RunicArtifex.Command'))
        self.assertFalse(nuget_policy.glob_matches('RunicArtifex.CommandLine*', 'My.RunicArtifex.CommandLine'))
        self.assertFalse(nuget_policy.glob_matches('RunicArtifex.CommandLine*', 'RunicArtifexXCommandLine'))
        self.assertFalse(nuget_policy.glob_matches('RunicArtifex.CommandLine', 'RunicArtifex.CommandLine.Testing'))


class Ownership(unittest.TestCase):
    def test_lookups_need_no_key_and_tell_new_ids_from_published_ones(self):
        requests = []
        self.assertEqual(nuget_policy.ownership('RunicArtifex.CommandLine', registry(requests)), {'exists': True, 'owners': ['runic-artifex']})
        self.assertEqual(lookup('RunicArtifex.CommandLine.Single'), {'exists': True, 'owners': ['Runic-Artifex']})
        self.assertEqual(lookup('RunicArtifex.CommandLine.Unlisted'), {'exists': True, 'owners': None})
        self.assertEqual(lookup('RunicArtifex.CommandLine.New'), {'exists': False})
        # Public endpoints only: the opener gets a bare URL, so no key or header can reach it.
        self.assertEqual(requests[0], 'https://api.nuget.org/v3/index.json')
        self.assertTrue(all(urllib.parse.urlsplit(url).hostname.endswith('.nuget.org') for url in requests))

    def test_only_a_404_means_absent(self):
        def failing(url, timeout=None):
            raise urllib.error.HTTPError(url, 503, 'Service Unavailable', {}, io.BytesIO())
        with self.assertRaisesRegex(RuntimeError, 'NuGet lookup failed: HTTP 503 https://api.nuget.org/v3/index.json'):
            nuget_policy.ownership('RunicArtifex.CommandLine', failing)


class CheckPush(unittest.TestCase):
    def test_an_id_outside_the_policy_fails_by_name_with_the_remedy(self):
        policy = {'owner': 'runic-artifex', 'packageGlobs': ['RunicArtifex.CommandLine', 'RunicArtifex.CommandLine.Spectre'], 'pushNewPackages': True}
        nuget_policy.check_push(['RunicArtifex.CommandLine'], policy, lookup, quiet)
        with self.assertRaises(RuntimeError) as caught:
            nuget_policy.check_push(['RunicArtifex.CommandLine', 'RunicArtifex.CommandLine.New', 'Other.Package'], policy, lookup, quiet)
        message = str(caught.exception)
        self.assertIn('nothing was published', message)
        self.assertIn("\n- RunicArtifex.CommandLine.New matches none of the policy's package globs "
                      '(RunicArtifex.CommandLine, RunicArtifex.CommandLine.Spectre).\n- Other.Package matches none', message)
        self.assertIn('then update eng/release/nuget-policy.json to match', message)
        self.assertNotIn('- RunicArtifex.CommandLine ', message)

    def test_a_covered_new_id_passes_with_a_notice_unless_the_policy_may_only_push_new_versions(self):
        messages, policy = [], {'owner': 'runic-artifex', 'packageGlobs': ['RunicArtifex.CommandLine*'], 'pushNewPackages': True}
        nuget_policy.check_push(['RunicArtifex.CommandLine', 'RunicArtifex.CommandLine.New', 'RunicArtifex.CommandLine.Unlisted'],
                                policy, lookup, messages.append)
        self.assertEqual(messages, [
            '::notice::RunicArtifex.CommandLine.New is a new nuget.org package ID; the mirrored policy of runic-artifex covers it '
            '(glob RunicArtifex.CommandLine*).',
            '::warning::RunicArtifex.CommandLine.Unlisted has no listed version on nuget.org, so its owners could not be checked.',
        ])
        with self.assertRaisesRegex(RuntimeError, 'RunicArtifex.CommandLine.New is a new nuget.org package ID, but the policy may only push new versions'):
            nuget_policy.check_push(['RunicArtifex.CommandLine.New'], {**policy, 'pushNewPackages': False}, lookup, quiet)

    def test_an_existing_id_that_runic_artifex_does_not_own_fails(self):
        # The mirrored policy's glob covers both IDs, so only the owner decides.
        with self.assertRaisesRegex(RuntimeError, 'RunicArtifex.CommandLine.Foreign is owned on nuget.org by someone-else, not by runic-artifex'):
            nuget_policy.check_push(['RunicArtifex.CommandLine.Foreign'], lookup=lookup, log=quiet)
        nuget_policy.check_push(['RunicArtifex.CommandLine.Single'], lookup=lookup, log=quiet)


class Mirror(unittest.TestCase):
    def packed_ids(self):
        """Every ID Command Line packs: eng/pack.sh's list, the IDs Publish preview accepts and every packable project."""
        pack = re.search(r'^packages=\(([^)]*)\)$', (ROOT / 'eng/pack.sh').read_text(encoding='utf-8'), re.M)
        self.assertTrue(pack, 'eng/pack.sh has no packages=(...) list')
        ids = set(pack.group(1).split()) | set(release.PACKAGES)
        for project in sorted((ROOT / 'packages').rglob('*.csproj')):
            text = project.read_text(encoding='utf-8')
            if re.search(r'<IsPackable>\s*true\s*</IsPackable>', text, re.I):
                package_id = re.search(r'<PackageId>\s*([^<\s]+)\s*</PackageId>', text)
                ids.add(package_id.group(1) if package_id else project.stem)
        return sorted(ids)

    def test_the_mirror_has_the_policy_fields(self):
        policy = nuget_policy.load_policy()
        self.assertEqual(sorted(policy), ['owner', 'packageGlobs', 'pushNewPackages'])
        self.assertEqual(policy['owner'], 'runic-artifex')
        self.assertIsInstance(policy['pushNewPackages'], bool)
        self.assertTrue(policy['packageGlobs'])
        self.assertTrue(all(isinstance(glob, str) and glob for glob in policy['packageGlobs']))

    def test_the_mirrored_policy_covers_every_package_command_line_packs(self):
        globs = nuget_policy.load_policy()['packageGlobs']
        packed = self.packed_ids()
        self.assertGreaterEqual(len(packed), len(release.PACKAGES))
        uncovered = [package_id for package_id in packed if not any(nuget_policy.glob_matches(glob, package_id) for glob in globs)]
        self.assertEqual(uncovered, [], f"packed IDs outside the trusted-publishing policy's globs ({', '.join(globs)}); "
                                        'see eng/release/README.md, "New NuGet package IDs"')


if __name__ == '__main__':
    unittest.main()
