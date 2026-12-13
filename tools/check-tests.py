#!/usr/bin/env python3
# Reads the .trx files `dotnet test --logger trx` wrote and fails if a test fails that is not in test/known-failures.txt.
# The known failures are tests that need GDI+, the Web Forms view engine, Thread.Abort or BinaryFormatter, or that expect
# .NET Framework's exact exception wording, type names or culture data (see BREAKING-CHANGES.md).
# Usage: check-tests.py <trx folder> [--write]   (--write records the current failures as the known list)
import sys, os, glob, xml.etree.ElementTree as ET
ns = '{http://microsoft.com/schemas/VisualStudio/TeamTest/2010}'
here = os.path.dirname(os.path.abspath(__file__)); known_file = os.path.join(here, '..', 'test', 'known-failures.txt')
failed, total, passed = set(), 0, 0
for f in glob.glob(os.path.join(sys.argv[1], '*.trx')):
    for u in ET.parse(f).getroot().iter(ns + 'UnitTestResult'):
        total += 1
        if u.get('outcome') == 'Failed': failed.add(u.get('testName'))
        if u.get('outcome') == 'Passed': passed += 1
if '--write' in sys.argv:
    open(known_file, 'w').write(''.join(t + '\n' for t in sorted(failed)))
    print(f'{len(failed)} known failures written'); sys.exit(0)
known = {l.rstrip('\n') for l in open(known_file) if l.strip()}
new = sorted(failed - known)
print(f'{total} tests, {passed} passed, {len(failed)} failed ({len(failed & known)} known, {len(new)} new)')
for t in new: print('NEW FAILURE:', t)
sys.exit(1 if new or total == 0 else 0)
