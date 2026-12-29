"""Check the packaged stdio tools using only an isolated fictional checkpoint."""
import json
from pathlib import Path
import shutil
import subprocess
import sys
import tempfile

package = Path(sys.argv[1]).resolve()
with tempfile.TemporaryDirectory() as scratch:
    root = Path(scratch)
    shutil.copytree(package / 'mcp', root / 'mcp')
    (root / 'Guide').mkdir()
    step = root / 'Guide' / 'Current-step.txt'
    proc = subprocess.Popen([root / 'mcp' / ('GuideMcp.exe' if sys.platform == 'win32' else 'GuideMcp')], stdin=subprocess.PIPE,
                            stdout=subprocess.PIPE, text=True, encoding="utf-8")

    def request(method, params, number=None):
        msg = dict(jsonrpc='2.0', method=method, params=params)
        if number is not None:
            msg['id'] = number
        print(json.dumps(msg), file=proc.stdin, flush=True)
        if number is not None:
            reply = json.loads(proc.stdout.readline())
            assert reply['id'] == number, reply
            return reply['result']

    def read(name, number):
        return request('tools/call', dict(name=name, arguments={}), number)['content'][0]['text']

    try:
        request('initialize', dict(protocolVersion='2025-06-18', capabilities={},
                clientInfo=dict(name='test', version='1')), 1)
        request('notifications/initialized', {})
        tools = request('tools/list', {}, 2)['tools']
        assert {t['name'] for t in tools} == {'practice_step', 'practice_guide', 'feedback_template'}
        assert all(t['annotations']['readOnlyHint'] for t in tools)
        assert read('practice_step', 3).startswith('Offline')
        sample = 'Round 1 | Design saved. Offer to stop here.'
        step.write_text(sample)
        assert read('practice_step', 4) == sample
        step.write_text(sample + '\nUnexpected text')
        assert read('practice_step', 5).startswith('Offline')
        for index, (name, doc) in enumerate([('practice_guide', 'Walkthrough.md'),
                                             ('feedback_template', 'Feedback.md')], 6):
            assert read(name, index) == (package / 'Guide' / doc).read_text()
        assert step.read_text() == sample + '\nUnexpected text'
    finally:
        proc.stdin.close()
        proc.wait(timeout=8)
    print('Three read-only tools verified with missing, valid and invalid checkpoints.')
