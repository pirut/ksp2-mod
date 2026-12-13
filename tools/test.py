"""Run managed simulation tests and static data checks. No Unity or KSP install required."""
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path
import subprocess
import sys
import os

ROOT = Path(__file__).resolve().parents[1]
os.chdir(ROOT)

def run(*cmd):
    print('+', *cmd, flush=True)
    subprocess.run(cmd, check=True)

def suite(project):
    name = str(project.relative_to(ROOT))
    cmd = ['dotnet', 'run', '--project', name, '-c', 'Release']
    r = subprocess.run(cmd, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True)
    print(name, r.stdout.strip(), sep='\n', flush=True)
    if r.returncode:
        raise SystemExit(f'{name} failed with status {r.returncode}')

def main():
    run('dotnet', 'build', 'Farbound.csproj', '-c', 'Release', '--nologo', '-warnaserror')
    projects = sorted((ROOT / 'tests').glob('*/*.csproj'))
    if len(projects) < 10:
        raise SystemExit('Missing simulation tests')
    with ThreadPoolExecutor(max_workers=3) as executor:
        list(executor.map(suite, projects))
    run(sys.executable, 'tools/coverage.py')
    run(sys.executable, '-m', 'unittest', 'discover', '-s', 'tests/Diagnostics', '-p', 'test_*.py')
    run(sys.executable, 'tools/worlds/build.py')
    run(sys.executable, 'tests/Exploration/check_sites.py')
    print('All project checks passed. Live KSP testing is separate.')

if __name__ == '__main__':
    main()
