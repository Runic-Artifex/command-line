#!/usr/bin/env python3
"""Publish only missing NuGet packages, rejecting same-version content drift and packages the trusted-publishing key
could not push (nuget_policy.py)."""
import hashlib
import re
import subprocess
import sys
import tempfile
import time
import urllib.error
import urllib.request
import zipfile
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import nuget_policy  # noqa: E402


def archive(path):
    with zipfile.ZipFile(path) as package:
        names = [entry.filename for entry in package.infolist() if not entry.is_dir()]
        if len(names) != len(set(names)):
            raise RuntimeError(f'Package archive contains duplicate entries: {path}')
        result = {}
        for entry in package.infolist():
            if entry.is_dir() or entry.filename == '.signature.p7s':
                continue
            result[entry.filename] = hashlib.sha256(package.read(entry)).hexdigest()
    return result


def download(url, destination):
    try:
        with urllib.request.urlopen(url, timeout=30) as response:
            if response.status != 200:
                raise RuntimeError(f'Unexpected registry response: {response.status}')
            destination.write_bytes(response.read())
            return True
    except urllib.error.HTTPError as error:
        if error.code == 404:
            return False
        raise RuntimeError(f'Registry lookup failed: HTTP {error.code}') from error


def identity(path):
    match = re.match(r'^(?P<name>.+)\.(?P<version>\d+\.\d+\.\d+(?:[-+][0-9A-Za-z.-]+)?)\.nupkg$', path.name)
    if not match:
        raise RuntimeError(f'Cannot derive package identity from {path.name}')
    return match.group('name'), match.group('version')


def equal(local, registry):
    return archive(local) == archive(registry)


def published(package, name, version):
    """Whether NuGet.org has this version; it fails when NuGet.org's contents differ."""
    package_id = name.lower()
    url = f'https://api.nuget.org/v3-flatcontainer/{package_id}/{version}/{package_id}.{version}.nupkg'
    with tempfile.TemporaryDirectory(prefix='rax-cli-registry-') as temporary:
        registered = Path(temporary) / 'registry.nupkg'
        if not download(url, registered):
            return False
        if not equal(package, registered):
            raise RuntimeError(f'Registry content differs for {name} {version}; choose a new version.')
        return True


def main():
    # --dry-run performs the registry comparison and reports what would be pushed.
    arguments = [argument for argument in sys.argv[1:] if argument != '--dry-run']
    dry_run = len(arguments) < len(sys.argv) - 1
    if len(arguments) != (2 if dry_run else 3):
        raise RuntimeError('Usage: publish-nuget.py <package-directory> <source> <api-key> | <package-directory> <source> --dry-run')
    directory = Path(arguments[0])
    source = arguments[1]
    api_key = None if dry_run else arguments[2]
    # Every registry read and the trusted-publishing check finish before the first push, so a package the policy's key
    # cannot push stops the release before anything is published.
    pending = []
    for package in sorted(directory.glob('*.nupkg')):
        name, version = identity(package)
        if published(package, name, version):
            print(f'{name} {version} already matches NuGet.org.')
        else:
            pending.append((package, name, version))
    nuget_policy.check_push([name for _, name, _ in pending])
    for package, name, version in pending:
        if dry_run:
            print(f'Would publish {name} {version}.')
            continue
        result = subprocess.run([
            'dotnet', 'nuget', 'push', str(package), '--source', source, '--api-key', api_key
        ], check=False)
        if result.returncode == 0:
            print(f'Published {name} {version}.')
            continue
        for _ in range(12):
            if published(package, name, version):
                print(f'{name} {version} was published concurrently and matches.')
                break
            time.sleep(2)
        else:
            raise RuntimeError(f'Could not publish or verify {name} {version}.')


if __name__ == '__main__':
    main()
