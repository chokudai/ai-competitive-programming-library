"""Build the self-contained GitHub Pages index using only the standard library."""
import json
from pathlib import Path

root = Path(__file__).resolve().parents[1]
entries = []
for line in (root / 'site/catalog.txt').read_text().splitlines():
    name, group, title, desc, keywords, hint = line.split('|')
    folder = 'examples' if group == '完成例' else 'snippets'
    file = f'{folder}/{name}.cs'
    code = (root / file).read_text()
    url = code.splitlines()[0].removeprefix('// Source: ')
    assert url.endswith('/' + file)
    entries.append(dict(name=name, group=group, title=title, desc=desc,
                        keywords=keywords, hint=hint, url=url, code=code))
assert {e['name'] for e in entries} == {p.stem for d in ('examples','snippets') for p in (root / d).glob('*.cs')}
html = (root / 'site/template.html').read_text()
(root / 'docs/index.html').write_text(html.replace('/*CATALOG*/', json.dumps(entries, ensure_ascii=False).replace('<', r'\u003c')))
