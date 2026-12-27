# -*- coding: utf-8 -*-
"""Build 27: Hard mode only HUD label DANKBOOKS -> Notebooks.

Only the runtime UpdateNotebookCount hard branch is changed. The mode2016
DANKBOOKS assignment and all other modes are left untouched.
"""
import os


def patch(proj, log):
    path = os.path.join(proj, 'Assets', 'Scripts', 'Assembly-CSharp', 'GameControllerScript.cs')
    if not os.path.isfile(path):
        log('WARNING build27 missing GameControllerScript.cs')
        return 1
    s = open(path, encoding='utf-8').read()
    old = ('\t\t\tif (mode == "hard" && nbLabel != null)\n'
           '\t\t\t{\n'
           '\t\t\t\tnbLabel.text = "DANKBOOKS";\n'
           '\t\t\t}')
    new = ('\t\t\tif (mode == "hard" && nbLabel != null)\n'
           '\t\t\t{\n'
           '\t\t\t\tnbLabel.text = "Notebooks";\n'
           '\t\t\t}')
    n = s.count(old)
    if n != 1:
        log('WARNING build27 hard notebook label matches=%d' % n)
        return 1
    s = s.replace(old, new, 1)
    open(path, 'w', encoding='utf-8').write(s)
    log('build27 hard notebook label -> Notebooks: 1')
    log('build27 warnings=0')
    return 0
