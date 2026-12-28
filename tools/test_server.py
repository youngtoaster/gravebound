"""Boot the packaged mod in CI until recipe setup. No players, ports or world needed."""
import os
import sys
import subprocess
import time
from pathlib import Path

game, save = (Path(p).resolve() for p in sys.argv[1:])
assert os.environ.get('GITHUB_ACTIONS') == 'true', "Use this only with the isolated build runner."
mods = save / 'Mods'
assert (mods / 'Gravebound.tmod').is_file()
(mods / 'enabled.json').write_text('["Gravebound"]')
env = dict(os.environ, LD_LIBRARY_PATH=str(game / 'Libraries/Native/Linux'),
           SDL_VIDEODRIVER='dummy', SDL_AUDIODRIVER='dummy')
marker = 'Gravebound recipes loaded: 19 enabled, 15 distinct items'
log = save / 'startup.log'
with log.open('w') as output:
    proc = subprocess.Popen(['dotnet','tModLoader.dll','-server','-nosteam','-noupnp','-ip','127.0.0.1',
                             '-tmlsavedirectory',str(save),'-modpath',str(mods)],
                            cwd=game, stdin=subprocess.PIPE, stdout=output,
                            stderr=subprocess.STDOUT, env=env)
    try:
        for _ in range(120):
            data = log.read_text(errors='replace')
            if marker in data:
                print(marker)
                break
            if proc.poll() is not None or 'Gravebound recipes loaded:' in data:
                break
            time.sleep(1)
        if marker not in data:
            print(data[-4800:])
            for path in (save / 'Logs').glob('server.log'):
                print(path.read_text(errors='replace')[-2400:])
            raise SystemExit("Gravebound did not register the complete recipe catalog.")
    finally:
        if proc.poll() is None:
            proc.terminate()
            try:
                proc.wait(timeout=5)
            except subprocess.TimeoutExpired:
                proc.kill()
                proc.wait()
