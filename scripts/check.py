"""Check that the widget manifest and its referenced files are present."""
from pathlib import Path
import json
import xml.etree.ElementTree as XML
import re

root = Path(__file__).resolve().parents[1]
app = root / 'app'
manifest = XML.parse(app / 'config.xml').getroot()
ns = {'w': 'http://www.w3.org/ns/widgets', 't': 'http://tizen.org/ns/widgets'}
identity = manifest.find('t:application', ns)
assert identity is not None, 'Missing application identity'
assert identity.get('package') == 'lobbyTV001', 'Keep the installed package identity stable'
assert identity.get('id') == 'lobbyTV001.Lobby', 'Keep the installed application ID stable'
assert manifest.get('version') == json.loads((root / 'package.json').read_text())['version'], 'Manifest/package versions differ'
for tag in ['content', 'icon']:
    node = manifest.find('w:' + tag, ns)
    assert node is not None and (app / node.get('src', '')).is_file(), 'Missing ' + tag + ' file'
assert all((app / name).is_file() for name in ['main.js', 'style.css'])
for reference in ['assets/wallpapers/catalog.js', 'assets/adaptive-ink.js', 'assets/font-catalog.js']:
    assert (app / reference).is_file(), 'Missing runtime catalogue: ' + reference
for filename in ['index.html']:
    source = (app / filename).read_text()
    pattern = r'(?:src|href)=[\"\']([^\"\']+)' if filename.endswith('.html') else r'from\s+[\"\']([^\"\']+)'
    for reference in re.findall(pattern, source):
        if ':' in reference or reference.startswith('$'):
            continue
        assert (app / reference).is_file(), 'Missing bundled resource: ' + reference
        if filename.endswith('.js'):
            assert reference.startswith(('./', '../')), 'Module imports must be relative paths'
for css in app.rglob('*.css'):
    source = re.sub(r'/\*.*?\*/', '', css.read_text(), flags=re.S)
    assert not re.search(r'(?:^|[;{}])\s*inset\s*:', source, re.I), 'Use explicit edges for Chromium 85: ' + str(css.relative_to(app))
    assert not re.search(r'(?:^|[;{}])\s*(?:row-|column-)?gap\s*:', source, re.I), 'Use child margins for older flex engines: ' + str(css.relative_to(app))
    for reference in re.findall(r'url\([\"\']?([^\)\"\']+)', source):
        if ':' not in reference:
            assert (css.parent / reference.split('?')[0]).is_file(), 'Missing CSS resource: ' + reference
# These resource names are constructed at runtime, so HTML/CSS reference checks cannot find them.
walls = json.loads((app / 'assets/wallpapers/SOURCES.json').read_text())
for wall in walls:
    for field in ['src', 'thumb']:
        assert (app / wall[field]).is_file(), 'Missing wallpaper: ' + wall[field]
    wall_id = wall['id']
    for suffix in ['study-soft', 'field-blur', 'field-frost', 'field-clear']:
        assert (app / ('assets/materials/' + wall_id + '-' + suffix + '.jpg')).is_file(), 'Missing registered material: ' + wall_id + '/' + suffix
    assert (app / ('assets/wallpapers/' + wall_id + '-panel.jpg')).is_file(), 'Missing panel backdrop: ' + wall_id
for icon in ['stremio', 'netflix', 'disneyplus', 'youtube', 'appletv', 'primevideo', 'abciview', 'sbs', 'applemusic', 'art', 'apps', 'settings']:
    assert (app / ('assets/icons/' + icon + '.svg')).is_file(), 'Missing icon: ' + icon


def csproj_field(text, name, where):
    match = re.search(r'<' + name + r'>\s*([^<]+?)\s*</' + name + r'>', text)
    assert match, 'Missing <' + name + '> in ' + where
    return match.group(1)


# The plugin version fields must stay in lockstep. The Emby update checker compares the running
# AssemblyVersion against the release tag (from <Version>), so a stale AssemblyVersion means "update
# available" forever; the Jellyfin manifest is built from <AssemblyVersion>, so a stale one mislabels the
# release. <Version> is x.y.z and <AssemblyVersion>/<FileVersion> must be exactly x.y.z.0.
for plugin in ['jellyfin-plugin', 'emby-plugin']:
    where = plugin + '/Lobby/Lobby.csproj'
    text = (root / plugin / 'Lobby' / 'Lobby.csproj').read_text()
    version = csproj_field(text, 'Version', where)
    assert re.fullmatch(r'\d+\.\d+\.\d+', version), where + ': <Version> must be x.y.z, got ' + version
    expected = version + '.0'
    for name in ['AssemblyVersion', 'FileVersion']:
        got = csproj_field(text, name, where)
        assert got == expected, (
            where + ': <' + name + '> is ' + got + ' but <Version> is ' + version + ' (expected ' + expected
            + '). Bump <Version>, <AssemblyVersion> and <FileVersion> together.')

print('Widget identity, version and bundled resources are valid.')
print('Plugin version fields (Version/AssemblyVersion/FileVersion) are in sync.')
