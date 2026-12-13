#!/bin/bash
# Regenerates the .NET 10 test projects and applies the Windows line-ending setup plus the two documented test-side fixes.
set -e; cd /home/user/work/mvc6
python3 gen-tests.py
printf '<Project>\n</Project>\n' > test/Directory.Build.props; printf '<Project>\n  <Import Project="../Directory.Build.targets" />\n</Project>\n' > test/Directory.Build.targets
find test -mindepth 2 -maxdepth 2 -name "Directory.Build.*" -delete
python3 winnl-tests.py test
python3 test-fixes.py
