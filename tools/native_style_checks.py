"""Independent V41 style contract for decoded LibreDWG sample checks.

These expectations come from the engineer's revision, not the C# writer.
Select --style legacy explicitly when checking retained V29–V40 artifacts;
never infer an older contract merely because a new export has a wrong color.
"""
FIXED_COLORS = {
    'TEXT': 'ffffff', 'MEMBER_LABELS': 'ffffff', 'BRIDGING_LABELS': 'ffffff',
    'JOISTS': 'd000a0', 'BEAMS': '244a9c', 'GRID': 'a0a0a0', 'BRIDGING': '00b050',
}
# LibreDWG's linewt is a DWG enumeration index, not hundredths of a millimeter.
FIXED_WEIGHTS = {'TEXT': 5, 'MEMBER_LABELS': 5, 'BRIDGING_LABELS': 5,
                 'JOISTS': 11, 'BEAMS': 11, 'GRID': 5, 'BRIDGING': 7}


def style_argument(parser):
    parser.add_argument('--style', choices=('fixed-v41', 'legacy'), default='fixed-v41',
                        help='Expected export contract; legacy retains the original V29–V40 palette assertions.')


def white(color):
    rgb = color.get('rgb', '').lower()
    # A true-color value wins over any decoded auxiliary color index.
    if rgb.startswith('c2'):
        return rgb[-6:] == 'ffffff'
    if rgb == 'c3000007':
        return True  # CMC method C3 stores ACI 7 even when the auxiliary index is 256.
    return color.get('index') == 7 and rgb == '000000'


def fixed_layers(objects, names):
    layers = {o['name']: o for o in objects if o.get('object') == 'LAYER'}
    for name in names:
        layer = layers[name]
        rgb = FIXED_COLORS[name]
        matches = white(layer['color']) if rgb == 'ffffff' else layer['color'].get('rgb', '').lower().endswith(rgb)
        assert matches, (name, 'color', layer['color'], rgb)
        assert layer['linewt'] == FIXED_WEIGHTS[name], (name, 'lineweight', layer['linewt'], FIXED_WEIGHTS[name])


def fixed_text(entities):
    for entity in entities:
        assert entity['entity'] in ('TEXT', 'MTEXT')
        assert entity['color']['index'] == 7 and white(entity['color']), ('text color', entity.get('text', entity.get('text_value')), entity['color'])
        assert entity['linewt'] == 5, ('text must explicitly use 0.18 mm', entity.get('text', entity.get('text_value')), entity['linewt'])


def resolved_lineweight(entity, handles):
    value = entity['linewt']
    return handles[entity['layer'][-1]]['linewt'] if value == 29 else value
