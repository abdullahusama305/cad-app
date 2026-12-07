"""Decode values actually rendered by the approved AISC dimensioning tool.

Selection names, displayed headings and raw values remain in the source capture.
Detailing fractions are not substituted for unrounded design dimensions.
"""
from fractions import Fraction
import re


def number(text):
    text = re.sub(r'\s+', ' ', text.strip())
    text = re.sub(r'\s*-\s*', '-', text)
    if not re.fullmatch(r'\d+(?:\.\d+)?(?:[- ]\d+/\d+|/\d+)?', text):
        return None
    parts = re.split(r'[- ]', text)
    value = sum((Fraction(p) for p in parts), Fraction(0))
    denominator = value.denominator
    for factor in (2, 5):
        while denominator % factor == 0:
            denominator //= factor
    if denominator != 1:
        return None  # Preserve unusual non-terminating fractions in the raw capture for review.
    return int(value) if value.denominator == 1 else float(value)


def properties(record):
    result = []
    for field in record['fields']:
        value = number(field['value'])
        if value is None:
            continue  # Blank or unavailable source fields are never zero.
        key = field['field'].split()[0]
        unit = 'in'
        if key == 'area':
            name, unit = 'Area of section', 'in²'
        elif key == 'weight':
            name, unit = 'Nominal weight', 'lb/ft'
        elif key.endswith('-B-fdet'):
            name = 'Leg width (detailing)' if re.match(r'L\d*-', key) else 'Flange width (detailing)'
        elif key.endswith('-D-det'):
            name = 'Leg depth (detailing)' if re.match(r'L\d*-', key) else 'Depth (detailing)'
        elif key.endswith('-t-fdet'):
            name = 'Flange thickness (detailing)'
        elif key.endswith('-OD'):
            name = 'Outside diameter'
        elif key.endswith('-ID'):
            name = 'Inside diameter'
        elif key.startswith('HSS') and key.endswith('-B'):
            name = 'Outside width'
        elif key.startswith('HSS') and key.endswith('-HT'):
            name = 'Outside height'
        elif (key.startswith('HSS') or key.startswith('PIPE')) and key.endswith('-t-w'):
            name = 'Nominal wall thickness'
        elif (key.startswith('HSS') or key.startswith('PIPE')) and key.endswith('-t-wdet'):
            name = 'Design wall thickness'
        elif key.endswith('-t-wdet2'):
            name = 'Half web thickness (detailing)'
        elif key.endswith('-t-wdet'):
            name = 'Leg thickness (detailing)' if re.match(r'L\d*-', key) else 'Web thickness (detailing)'
        elif key.endswith('-gage'):
            name = 'Gage'
        else:
            # Keep the source's symbol when a descriptive interpretation is not established.
            name = 'Source dimension ' + key
        origin = 'Published AISC dimensioning tool; raw value ' + field['value']
        if 'detailing' in name or key.endswith(('-K-1', '-K-det')):
            origin += '; rounded detailing value, not an unrounded design property'
        heading = record.get('displayName', record['name'])
        source = record['url'] + ' — selection ' + record['name'] + '; heading ' + heading + '; field ' + key
        result.append(dict(Name=name, Value=value, Unit=unit, Origin=origin, SourceRecord=source))
    return result
