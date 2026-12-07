#!/usr/bin/env python3
"""Check the consistency of a manually transcribed research benchmark.

This verifies arithmetic and transcription consistency, not structural adequacy,
an SJI rule, a general piece-marking algorithm, or a production units parser.
Expected counts and lengths are independently recorded from the supplied PDFs.
"""

import json
import re
from collections import Counter
from fractions import Fraction
from pathlib import Path


ROOT = Path(__file__).resolve().parent.parent


def inches(value):
    """Parse only the architectural notation used in this evidence fixture."""
    match = re.fullmatch(
        r'(?P<sign>-)?(?:(?P<feet>\d+)\'-)?'
        r'(?P<whole>\d+)(?: (?P<num>\d+)/(?P<den>\d+))?"', value
    )
    if not match:
        raise ValueError(f"Unsupported fixture notation: {value!r}")
    part = match.groupdict()
    result = Fraction(int(part['feet'] or 0) * 12 + int(part['whole']))
    if part['num'] is not None:
        result += Fraction(int(part['num']), int(part['den']))
    return -result if part['sign'] else result


def main():
    fixture = json.loads(
        (ROOT / 'research/benchmarks/charlotte-observed.json').read_text()
    )
    rows = fixture['rows']
    errors = []
    marks = [row['mark'] for row in rows]
    if len(rows) != fixture['expected_piece_mark_rows']:
        errors.append('Piece-mark row count differs from the recorded count')
    if len(set(marks)) != len(marks):
        errors.append('Duplicate piece mark in the transcribed rows')
    totals = Counter()
    for row in rows:
        quantity = row['quantity']
        if type(quantity) is not int or quantity <= 0:
            errors.append(f"{row['mark']}: invalid quantity")
            continue
        totals[row['plan']] += quantity
        calculated = sum(inches(row[key]) for key in (
            'reference_length', 'extension_left', 'extension_right'
        ))
        if calculated != inches(row['overall_length']):
            errors.append(f"{row['mark']}: signed extension arithmetic mismatch")
    if sum(totals.values()) != fixture['expected_total_quantity']:
        errors.append('Total quantity differs from the printed BOM total')
    if dict(totals) != fixture['expected_plan_quantities']:
        errors.append('Plan quantities differ from the drawing observations')

    by_mark = {row['mark']: row for row in rows}
    for mark in ('J15', 'J16', 'J17', 'J18'):
        if 'SD2' not in by_mark.get(mark, {}).get('note_codes', []):
            errors.append(f'{mark}: rendered SD2 note missing from transcription')
    if errors:
        for error in errors:
            print('FAIL:', error)
        return 1
    print(f"PASS: {len(rows)} mark rows, {sum(totals.values())} joists")
    print('Plan totals:', ', '.join(f'{k}={v}' for k, v in totals.items()))
    print('PASS: 18 exact signed-length reconciliations; rendered SD2 notes retained')
    print('Scope: sample consistency only; engineer review remains pending')
    return 0


if __name__ == '__main__':
    raise SystemExit(main())
