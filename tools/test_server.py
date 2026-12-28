"""Load the built mod and an isolated test mod in a disposable localhost world."""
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
env['GRAVEBOUND_DISPOSABLE_WORLD'] = 'yes'
test_mod = (Path(__file__).parent / "GaolTest").resolve()
subprocess.run(['dotnet','tModLoader.dll','-server','-build',str(test_mod),
                '-tmlsavedirectory',str(save),'-modpath',str(mods)],cwd=game,env=env,check=True,timeout=90)
(mods / 'enabled.json').write_text('["Gravebound","GaolTest"]')
world = save / 'GaolTestWorld.wld'
assert not world.exists()
marker = 'Gravebound recipes loaded: 19 enabled, 15 distinct items'
world_ok = 'Gravebound world passed:'
log = save / 'startup.log'
with log.open('w') as output:
    proc = subprocess.Popen(['dotnet','tModLoader.dll','-server','-nosteam','-noupnp','-ip','127.0.0.1',
                             '-world',str(world),'-worldname','GaolTestWorld','-autocreate','1',
                             '-seed','GraveboundTest340','-maxplayers','1',
                             '-tmlsavedirectory',str(save),'-modpath',str(mods)],
                            cwd=game, stdin=subprocess.PIPE, stdout=output,
                            stderr=subprocess.STDOUT, env=env)
    try:
        for _ in range(210):
            data = log.read_text(errors='replace')
            if marker in data and world_ok in data:
                print(marker)
                print(next(line for line in data.splitlines() if world_ok in line))
                break
            if proc.poll() is not None or ('Gravebound recipes loaded:' in data and marker not in data):
                break
            time.sleep(1)
        if marker not in data or world_ok not in data:
            print(data[-4800:])
            for path in (save / 'Logs').glob('server.log'):
                print(path.read_text(errors='replace')[-2400:])
            raise SystemExit("Gravebound did not pass the recipe and world checks.")
    finally:
        if proc.poll() is None:
            proc.terminate()
            try:
                proc.wait(timeout=5)
            except subprocess.TimeoutExpired:
                proc.kill()
                proc.wait()
