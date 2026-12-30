#!/usr/bin/env python3
"""Closes Steam's menu when it opens in front of Enso at launch, on the Steam Frame.

SteamVR opens its menu over a sideloaded VR app just as the app starts to draw, and an
app can't close that menu itself. This runs on the headset, outside Enso. It waits for
Enso to start, and for the first minute it closes the menu the way Resume does. If you
open the menu yourself in that minute, it stops for that launch.

On the Frame, as the normal user (no password needed):
  python3 enso-start-fix.py install   set it up; it also starts with the headset
  python3 enso-start-fix.py status    show whether it runs, and what it did lately
  python3 enso-start-fix.py remove    take it away again

It uses only Python's standard library, talks only to Steam on the headset itself, and
keeps its files in ~/.local/share/enso-start-fix.
"""
import base64
import glob
import json
import os
import shutil
import socket
import struct
import subprocess
import sys
import time
import urllib.request

PACKAGES = {'com.tindrum.ensosoundscapes': 'Enso 1.0', 'com.tindrum.enso11': 'Enso 1.1'}
HOME = os.path.expanduser('~')
APPS = f'{HOME}/Applications/Android'  # where Frame Control installs them, each in a folder named after its package
VRCMD = os.environ.get('ENSO_VRCMD', '/opt/steamvr/bin/linuxarm64/vrcmd')
STEAM_UI = os.environ.get('ENSO_STEAM_UI', 'http://127.0.0.1:8080/json')

FOLDER = f'{HOME}/.local/share/enso-start-fix'
LOG = f'{FOLDER}/log.txt'
SERVICE = 'enso-start-fix.service'
UNIT = f'{HOME}/.config/systemd/user/{SERVICE}'

START_LIMIT = 120   # seconds to wait for Enso's first picture
NO_COUNT = 25       # start closing the menu after this long if SteamVR reports no pictures
WATCH = 60          # how long to keep the menu closed after the first picture
WATCH_BLIND = 20    # the same, when a press of the Steam button can't be noticed
POLL = 0.3

HIDE_MENU = '''(async () => {
  const menu = SteamClient.OpenVR.VROverlay;
  if (!await menu.IsDashboardVisible()) return false;
  await menu.HideDashboard();
  return true;
})()'''


def log(text):
    line = time.strftime('%Y-%m-%d %H:%M:%S  ') + text
    print(line, flush=True)
    try:
        if os.path.exists(LOG) and os.path.getsize(LOG) > 200_000:
            os.replace(LOG, LOG + '.old')
        with open(LOG, 'a', encoding='utf-8') as f:
            f.write(line + '\n')
    except OSError:
        pass


# ---------------- Steam's own interface ----------------

def in_steam(js, timeout=5):
    """Runs JavaScript in Steam's interface, through its debugging port on the headset."""
    direct = urllib.request.build_opener(urllib.request.ProxyHandler({}))
    with direct.open(STEAM_UI, timeout=timeout) as reply:
        pages = json.load(reply)
    url = next((p.get('webSocketDebuggerUrl') for p in pages if p.get('title') == 'SharedJSContext'), None)
    if not url:
        raise OSError("Steam's interface isn't ready")
    address, path = url[len('ws://'):].split('/', 1)
    host, port = address.rsplit(':', 1)
    with socket.create_connection((host, int(port)), timeout=timeout) as s:
        key = base64.b64encode(os.urandom(16)).decode()
        s.sendall((f'GET /{path} HTTP/1.1\r\nHost: {address}\r\nUpgrade: websocket\r\nConnection: Upgrade\r\n'
                   f'Sec-WebSocket-Key: {key}\r\nSec-WebSocket-Version: 13\r\n\r\n').encode())
        stream = s.makefile('rb')
        if b' 101 ' not in stream.readline():
            raise OSError('Steam refused the connection')
        while stream.readline() not in (b'\r\n', b''):
            pass
        data = json.dumps({'id': 1, 'method': 'Runtime.evaluate', 'params': {
            'expression': js, 'awaitPromise': True, 'returnByValue': True}}).encode()
        mask = os.urandom(4)
        size = bytes([0x80 | len(data)]) if len(data) < 126 else b'\xfe' + struct.pack('>H', len(data))
        s.sendall(b'\x81' + size + mask + bytes(b ^ mask[i % 4] for i, b in enumerate(data)))
        while True:
            answer = json.loads(read_message(stream))
            if answer.get('id') == 1:
                break
    result = answer.get('result', {})
    if 'exceptionDetails' in result or 'error' in answer:
        raise OSError('Steam said: ' + json.dumps(result.get('exceptionDetails') or answer['error'])[:300])
    return result.get('result', {}).get('value')


def read_message(stream):
    message = b''
    while True:
        head = stream.read(2)
        if len(head) < 2 or head[0] & 0x0f == 8:
            raise OSError('Steam closed the connection')
        size = head[1] & 0x7f
        if size == 126:
            size = struct.unpack('>H', stream.read(2))[0]
        elif size == 127:
            size = struct.unpack('>Q', stream.read(8))[0]
        part = stream.read(size)
        if head[0] & 0x0f in (9, 10):
            continue
        message += part
        if head[0] & 0x80:
            return message


# ---------------- what is going on ----------------

def enso_running():
    """The packages whose launch script (Frame Control's) runs: from Play until that Enso has quit."""
    scripts = {f'/Applications/Android/{p}/launch.sh'.encode(): p for p in PACKAGES}
    running = set()
    for path in glob.glob('/proc/[0-9]*/cmdline'):
        try:
            with open(path, 'rb') as f:
                words = f.read().split(b'\0')[:3]
            running.update(p for script, p in scripts.items() if any(word.endswith(script) for word in words))
        except OSError:
            pass
    return running


def pictures(package):
    """How many pictures Enso has sent to SteamVR, or None if SteamVR doesn't list it."""
    try:
        with open(f'{APPS}/{package}/shortcut.id') as f:
            key = 'steam.app.' + f.read().strip()
        rows = json.loads(subprocess.run([VRCMD, '--stats'], capture_output=True, timeout=10).stdout)
        return next((r.get('frame_submits') for r in rows if isinstance(r, dict) and r.get('key') == key), None)
    except (OSError, ValueError, TypeError, subprocess.SubprocessError):
        return None


class SteamButton:
    """Notices the Steam button, from the lines SteamVR writes to its log."""

    def __init__(self):
        logs = [p for folder in ('.local/share/Steam/logs', '.config/openvr/logs', '.steam/steam/logs')
                for p in glob.glob(f'{HOME}/{folder}/vrwebhelper_systemui.txt')]
        self.path = max(logs, key=os.path.getmtime) if logs else None
        self.seen = os.path.getsize(self.path) if logs else 0

    def pressed(self):
        if not self.path:
            return False
        try:
            if os.path.getsize(self.path) < self.seen:
                self.seen = 0  # SteamVR started a new log
            with open(self.path, 'rb') as f:
                f.seek(self.seen)
                new = f.read()
            self.seen += len(new)
        except OSError:
            return False
        return b'toggle_dashboard_action' in new


# ---------------- the job ----------------

def watch_launch(package):
    begun = time.monotonic()
    log(PACKAGES[package] + ' is starting.')
    while not pictures(package):
        waited = time.monotonic() - begun
        if package not in enso_running():
            return log('Enso stopped before it showed anything.')
        if waited > NO_COUNT and pictures(package) is None:
            log("SteamVR doesn't say whether Enso is showing, so closing the menu from now on.")
            break
        if waited > START_LIMIT:
            return log('Enso showed nothing for 2 minutes. Giving up on this launch.')
        time.sleep(POLL)
    else:
        log(f'Enso is showing, {time.monotonic() - begun:.1f} seconds after Play.')

    button = SteamButton()
    first = time.monotonic()
    closed, problem = 0, None
    while time.monotonic() - first < (WATCH if button.path else WATCH_BLIND):
        if package not in enso_running():
            break
        if button.pressed():
            log('You pressed the Steam button, so leaving the menu alone.')
            break
        try:
            if in_steam(HIDE_MENU):
                closed += 1
                log(f"Closed Steam's menu, {time.monotonic() - first:.1f} seconds after Enso showed.")
        except (OSError, ValueError) as e:
            if str(e) != problem:
                problem = str(e)
                log("Couldn't reach Steam: " + problem)
        time.sleep(POLL)
    if not closed:
        log("Steam's menu wasn't closed during this launch.")


def run():
    os.makedirs(FOLDER, exist_ok=True)
    log('Ready.')
    was_running = enso_running()  # leave a session alone that began before this did
    while True:
        running = enso_running()
        for package in running - was_running:
            watch_launch(package)
        was_running = running  # as it was before watching, so a second Enso started meanwhile is noticed too
        time.sleep(1)


# ---------------- setting up ----------------

def systemctl(*args, check=True):
    return subprocess.run(['systemctl', '--user', *args], check=check, capture_output=True, text=True)


def installed():
    return [p for p in PACKAGES if os.path.isdir(f'{APPS}/{p}')]


def install():
    if not installed():
        print(f"Enso isn't in {APPS}. Install it with Frame Control, then run this again.")
        return 1
    os.makedirs(FOLDER, exist_ok=True)
    os.makedirs(os.path.dirname(UNIT), exist_ok=True)
    program = f'{FOLDER}/enso-start-fix.py'
    if os.path.realpath(__file__) != os.path.realpath(program):
        shutil.copyfile(__file__, program)
    with open(UNIT, 'w') as f:
        f.write("[Unit]\nDescription=Close Steam's menu when Enso starts\n\n"
                '[Service]\nExecStart=/usr/bin/env python3 %h/.local/share/enso-start-fix/enso-start-fix.py run\n'
                'Restart=on-failure\nRestartSec=5\n\n[Install]\nWantedBy=default.target\n')
    try:
        systemctl('daemon-reload')
        systemctl('enable', SERVICE)
        systemctl('restart', SERVICE)
    except subprocess.CalledProcessError as e:
        print("Couldn't start it: " + e.stderr.strip())
        return 1
    print('Installed. Start Enso from Steam to try it.\n')
    time.sleep(1)
    return status()


def status():
    state = systemctl('is-active', SERVICE, check=False).stdout.strip() or 'unknown'
    print('Start fix:       ' + ('running' if state == 'active' else 'NOT running (' + state + ')'))
    if not installed():
        print('Enso:            not installed by Frame Control')
    for package in installed():
        name = (PACKAGES[package] + ':').ljust(17)
        if os.path.exists(f'{APPS}/{package}/lepton-show-flatscreen'):
            print(name + 'installed as a FLAT app. Install it again with Android display set to VR app.')
        else:
            print(name + 'installed as a VR app')
    try:
        in_steam('1')
        print('Steam:           answers')
    except (OSError, ValueError) as e:
        print("Steam:           doesn't answer (" + str(e) + ')')
    if os.path.exists(LOG):
        with open(LOG, encoding='utf-8') as f:
            print('\nLately:\n' + ''.join(f.readlines()[-12:]), end='')
    return 0


def remove():
    systemctl('disable', '--now', SERVICE, check=False)
    if os.path.exists(UNIT):
        os.remove(UNIT)
    systemctl('daemon-reload', check=False)
    shutil.rmtree(FOLDER, ignore_errors=True)
    print('Removed.')
    return 0


if __name__ == '__main__':
    command = {'install': install, 'status': status, 'remove': remove, 'run': run}.get(''.join(sys.argv[1:]))
    if not command:
        sys.exit(__doc__)
    sys.exit(command())
