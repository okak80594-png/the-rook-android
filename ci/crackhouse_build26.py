# -*- coding: utf-8 -*-
"""Build 26 runtime/source fixes for Raldi's CrackHouse Modded.

- Rank full-width backdrop on wide phones (no texture/audio edits)
- Principal / Playtime Van Man catch reliability + NavMesh/NRE guards
- Cache per-frame proximity colliders + Cinemachine lookups, guard AI agents
"""
import os
import re


def _replace_method(src, sig, new_code):
    i = src.find(sig)
    if i < 0:
        return src, False
    j = src.find('{', i)
    if j < 0:
        return src, False
    depth = 0
    k = j
    in_str = None
    esc = False
    while k < len(src):
        c = src[k]
        if in_str:
            if esc:
                esc = False
            elif c == '\\':
                esc = True
            elif c == in_str:
                in_str = None
        else:
            if c == '"' or c == "'":
                in_str = c
            elif c == '{':
                depth += 1
            elif c == '}':
                depth -= 1
                if depth == 0:
                    break
        k += 1
    if depth != 0:
        return src, False
    new_code = new_code.strip('\n')
    return src[:i] + new_code + src[k + 1:], True


def patch(proj, log):
    assets = os.path.join(proj, 'Assets')
    asm = os.path.join(assets, 'Scripts', 'Assembly-CSharp')
    warn = 0

    def read(p):
        try:
            with open(p, 'r', encoding='utf-8', errors='replace') as f:
                return f.read()
        except Exception:
            return ''

    def write(p, s):
        with open(p, 'w', encoding='utf-8') as f:
            f.write(s)

    def patch_asm(name, fn):
        nonlocal warn
        p = os.path.join(asm, name)
        src = read(p)
        if not src:
            log('WARNING build26 missing %s' % name)
            warn += 1
            return
        orig = src
        src = fn(src)
        if src == orig:
            log('WARNING build26 no change %s' % name)
            warn += 1
            return
        write(p, src)
        log('build26 patched %s' % name)

    def apply_methods(src, methods, snippets=(), inserts=()):
        for sig, code in methods:
            src, ok = _replace_method(src, sig, code)
            if not ok:
                raise ValueError('method missing: ' + sig)
        for old, new in snippets:
            if old not in src:
                raise ValueError('snippet missing: ' + old[:60].replace('\n', '\\n'))
            src = src.replace(old, new, 1)
        for marker, text in inserts:
            if marker not in src:
                raise ValueError('insert marker missing: ' + marker[:60])
            src = src.replace(marker, text + marker, 1)
        return src

    # ------------------------------------------------------------ PrincipalScript
    principal_methods = [
        ('\tprivate void Update()', '''\tprivate void Update()
\t{
\t\tif (dead && deadtime > 1f)
\t\t{
\t\t\tdeadtime -= Time.deltaTime;
\t\t}
\t\telse if (dead && deadtime < 1f)
\t\t{
\t\t\tif (AgentReady()) agent.speed = 30f;
\t\t\tdead = false;
\t\t\tif (poses != null && poses.Length > 1)
\t\t\t{
\t\t\t\tif (poses[1] != null) poses[1].SetActive(value: true);
\t\t\t\tif (poses[0] != null) poses[0].SetActive(value: false);
\t\t\t}
\t\t}
\t\tgiveUpTimer -= Time.deltaTime;
\t\tif (whistleDelay > 0f)
\t\t{
\t\t\twhistleDelay -= Time.deltaTime;
\t\t}
\t\telse if (!angry && GameControllerScript.current != null && !GameControllerScript.current.finaleMode)
\t\t{
\t\t\tif (audioDevice != null && whistle != null) audioDevice.PlayOneShot(whistle);
\t\t\tif (sb != null) sb.Add3DSubtitle("*Whistle*", whistleDelay, Color.white, base.transform);
\t\t\twhistleDelay = (whistle != null ? whistle.length : 1f) + (float)Random.Range(15, 35);
\t\t}
\t\tif (playerScript != null && seesRuleBreak && !playerScript.outside && giveUpTimer <= 0f)
\t\t{
\t\t\ttimeSeenRuleBreak += 1f * Time.deltaTime;
\t\t\tif ((double)timeSeenRuleBreak >= 0.5 && !angry && !chaseVanman && !playerScript.inGas)
\t\t\t{
\t\t\t\trememberedRuleBreak = playerScript.guiltType;
\t\t\t\tangry = true;
\t\t\t\tseesRuleBreak = false;
\t\t\t\ttimeSeenRuleBreak = 0f;
\t\t\t\tTargetPlayer();
\t\t\t\tCorrectPlayer();
\t\t\t}
\t\t}
\t\telse
\t\t{
\t\t\ttimeSeenRuleBreak = 0f;
\t\t\tif (angry && playerScript != null && rememberedRuleBreak != playerScript.guiltType && PlayerPrefs.GetFloat("minimum_wage") == 1f && !playerScript.inGas)
\t\t\t{
\t\t\t\tif (audioQueue != null)
\t\t\t\t{
\t\t\t\t\taudioQueue.ClearAudioQueue();
\t\t\t\t\taudioQueue.QueueAudio(audFuckThis);
\t\t\t\t}
\t\t\t\tif (audioDevice != null) audioDevice.Stop();
\t\t\t\tif (sb != null)
\t\t\t\t{
\t\t\t\t\tsb.RemoveSubtitle("*Whistle*");
\t\t\t\t\tif (audFuckThis != null) sb.Add3DSubtitle("I dont get Paid Enough For This", audFuckThis.length, Color.white, base.transform);
\t\t\t\t}
\t\t\t\tangry = false;
\t\t\t\tseesRuleBreak = false;
\t\t\t\ttimeSeenRuleBreak = 0f;
\t\t\t\tif (animator != null) animator.speed = 1f;
\t\t\t\tWander();
\t\t\t\tgiveUpTimer = 30f;
\t\t\t}
\t\t}
\t\tif (coolDown > 0f)
\t\t{
\t\t\tcoolDown -= 1f * Time.deltaTime;
\t\t}
\t}'''),
        ('\tpublic void VanManCatch()', '''\tpublic void VanManCatch()
\t{
\t\tif (angry || chaseVanman || dead) return;
\t\tif (PlayerPrefs.GetFloat("fuck_you_inparticular") == 1f) return;
\t\tGameControllerScript gc = GameControllerScript.current;
\t\tif (gc == null || gc.vanman == null || !gc.vanman.isKidnapped) return;
\t\tif (gc.vanmaninprison) return;
\t\tchaseVanman = true;
\t\tif (audioQueue != null) audioQueue.ClearAudioQueue();
\t\tif (audioDevice != null) audioDevice.Stop();
\t\tTargetVanman();
\t}'''),
        ('\tpublic void gunKill(float time)', '''\tpublic void gunKill(float time)
\t{
\t\tif (animator != null) animator.speed = 0f;
\t\tif (audioDevice != null && hit1 != null) audioDevice.PlayOneShot(hit1);
\t\tif (agent != null) agent.speed = 0f;
\t\tdeadtime = time;
\t\tdead = true;
\t\tif (poses != null && poses.Length > 1)
\t\t{
\t\t\tif (poses[1] != null) poses[1].SetActive(value: false);
\t\t\tif (poses[0] != null) poses[0].SetActive(value: true);
\t\t}
\t}'''),
        ('\tpublic void CatchVanman()', '''\tpublic void CatchVanman()
\t{
\t\tGameControllerScript gc = GameControllerScript.current;
\t\tif (gc == null || gc.vanman == null)
\t\t{
\t\t\tchaseVanman = false;
\t\t\treturn;
\t\t}
\t\tPlaytimeScript van = gc.vanman;
\t\tif (audioQueue != null)
\t\t{
\t\t\taudioQueue.ClearAudioQueue();
\t\t\tif (audNoKidnapping != null) audioQueue.QueueAudio(audNoKidnapping);
\t\t}
\t\tif (audioDevice != null) audioDevice.Stop();
\t\tif (sb != null)
\t\t{
\t\t\tsb.RemoveSubtitle("*Whistle*");
\t\t\tif (audNoKidnapping != null) sb.Add3DSubtitle("No Kidnapping in the Halls!", audNoKidnapping.length, Color.white, base.transform);
\t\t}
\t\tvan.kidnapTime = 0f;
\t\tvan.isKidnapped = false;
\t\tif (gc.playerTransform != null && van.dropoffPoint != null)
\t\t{
\t\t\tgc.playerTransform.position = van.dropoffPoint.transform.position;
\t\t}
\t\tif (gc.player != null && gc.player.cc != null) gc.player.cc.enabled = true;
\t\tvan.playCool = 15f;
\t\tNavMeshAgent vanAgent = van.GetComponent<NavMeshAgent>();
\t\tif (vanAgent != null && vanAgent.enabled && vanAgent.isOnNavMesh && afterReleasePos != null)
\t\t{
\t\t\tvanAgent.Warp(afterReleasePos.position);
\t\t}
\t\tif (animator != null) animator.speed = 1f;
\t\tangry = false;
\t\tchaseVanman = false;
\t\tvan.gameObject.SetActive(value: false);
\t\tif (solitareMan != null) solitareMan.SetActive(value: true);
\t\tif (isActiveAndEnabled)
\t\t{
\t\t\tStartCoroutine(WaitToReEnable());
\t\t}
\t\tIEnumerator WaitToReEnable()
\t\t{
\t\t\tgc.vanmaninprison = true;
\t\t\tyield return new WaitForSeconds(30f);
\t\t\tif (gc != null)
\t\t\t{
\t\t\t\tgc.vanmaninprison = false;
\t\t\t\tif (gc.vanman != null)
\t\t\t\t{
\t\t\t\t\tgc.vanman.gameObject.SetActive(value: true);
\t\t\t\t\tNavMeshAgent a = gc.vanman.GetComponent<NavMeshAgent>();
\t\t\t\t\tif (a != null && a.enabled && a.isOnNavMesh && afterReleasePos != null) a.Warp(afterReleasePos.position);
\t\t\t\t}
\t\t\t}
\t\t\tif (solitareMan != null) solitareMan.SetActive(value: false);
\t\t}
\t}'''),
        ('\tprivate void FixedUpdate()', '''\tprivate void FixedUpdate()
\t{
\t\tif (dead)
\t\t{
\t\t\tif (chaseVanman) chaseVanman = false;
\t\t\treturn;
\t\t}
\t\tif (!angry)
\t\t{
\t\t\tif (player != null && playerScript != null && !inOffice)
\t\t\t{
\t\t\t\taim = player.position - base.transform.position;
\t\t\t\tif (Physics.Raycast(base.transform.position, aim, out hit, float.PositiveInfinity, 769, QueryTriggerInteraction.Ignore) && hit.transform != null && hit.transform.tag == "Player" && playerScript.guilt > 0f && !playerScript.inGas && !angry)
\t\t\t\t{
\t\t\t\t\tseesRuleBreak = true;
\t\t\t\t}
\t\t\t\telse
\t\t\t\t{
\t\t\t\t\tseesRuleBreak = false;
\t\t\t\t\tif (AgentReady() && agent.velocity.magnitude <= 1f && coolDown <= 0f)
\t\t\t\t\t{
\t\t\t\t\t\tWander();
\t\t\t\t\t}
\t\t\t\t}
\t\t\t}
\t\t\telse
\t\t\t{
\t\t\t\tseesRuleBreak = false;
\t\t\t}
\t\t\tif (bully != null && bullyScript != null && !inOffice && !angry)
\t\t\t{
\t\t\t\taim = bully.position - base.transform.position;
\t\t\t\tif (Physics.Raycast(base.transform.position, aim, out hit, float.PositiveInfinity, 769) && hit.transform != null && hit.transform.name == "Its a Bully" && bullyScript.guilt > 0f)
\t\t\t\t{
\t\t\t\t\tTargetBully();
\t\t\t\t}
\t\t\t}
\t\t}
\t\telse if (!chaseVanman)
\t\t{
\t\t\tTargetPlayer();
\t\t}
\t\tif (chaseVanman)
\t\t{
\t\t\tTargetVanman();
\t\t\tTryCatchVanmanNow();
\t\t}
\t}'''),
        ('\tprivate void Wander()', '''\tprivate void Wander()
\t{
\t\tif (playerScript != null) playerScript.principalBugFixer = 1;
\t\tif (wanderer == null || wanderTarget == null || !AgentReady()) return;
\t\twanderer.GetNewTarget();
\t\tagent.SetDestination(wanderTarget.position);
\t\tagent.speed = 30f;
\t\tstartspeed = 5f;
\t\tif (animator != null) animator.speed = 1f;
\t\tif (agent.isStopped) agent.isStopped = false;
\t\tcoolDown = 1f;
\t}'''),
        ('\tprivate void TargetPlayer()', '''\tprivate void TargetPlayer()
\t{
\t\tif (player != null) SafeSetDestination(player.position);
\t\tcoolDown = 1f;
\t\tif (animator != null) animator.speed = 5f;
\t}'''),
        ('\tprivate void TargetBully()', '''\tprivate void TargetBully()
\t{
\t\tif (!bullySeen)
\t\t{
\t\t\tif (bully != null) SafeSetDestination(bully.position);
\t\t\tif (audioQueue != null)
\t\t\t{
\t\t\t\taudioQueue.ClearAudioQueue();
\t\t\t\taudioQueue.QueueAudio(audNoBullying);
\t\t\t}
\t\t\tif (audioDevice != null) audioDevice.Stop();
\t\t\tif (sb != null)
\t\t\t{
\t\t\t\tsb.RemoveSubtitle("*Whistle*");
\t\t\t\tif (audNoBullying != null) sb.Add3DSubtitle("No Being an asshole in the kitchen!", audNoBullying.length, Color.white, base.transform);
\t\t\t}
\t\t\tbullySeen = true;
\t\t}
\t}'''),
        ('\tprivate void TargetVanman()', '''\tprivate void TargetVanman()
\t{
\t\tGameControllerScript gc = GameControllerScript.current;
\t\tif (gc == null || gc.vanman == null || !gc.vanman.isKidnapped)
\t\t{
\t\t\tchaseVanman = false;
\t\t\treturn;
\t\t}
\t\tif (AgentReady())
\t\t{
\t\t\tagent.speed = 30f;
\t\t\tagent.SetDestination(gc.vanman.transform.position);
\t\t}
\t\tif (animator != null) animator.speed = 5f;
\t}'''),
        ('\tpublic void Goto()', '''\tpublic void Goto()
\t{
\t\tgiveUpTimer = 100f;
\t\tif (Aobject != null && player != null) Aobject.transform.position = player.position;
\t\tif (Aobject != null) SafeSetDestination(Aobject.transform.position);
\t\tif (animator != null) animator.speed = 5f;
\t\tif (AgentReady()) agent.speed = 100f;
\t\tcoolDown = 1f;
\t\tif (Aobject != null && wanderer != null && Vector3.Distance(Aobject.transform.position, wanderer.transform.position) <= 5f)
\t\t{
\t\t\tWander();
\t\t}
\t}'''),
        ('\tpublic void TriggerSolitare(Transform player)', '''\tpublic void TriggerSolitare(Transform player)
\t{
\t\tif (GameControllerScript.current == null) return;
\t\tif (GameControllerScript.current.hud != null) GameControllerScript.current.hud.SetActive(value: false);
\t\tinOffice = true;
\t\tisSolitareConfined = true;
\t\tSafeWarp(new Vector3(-73f, 0f, 157f));
\t\tif (AgentReady()) agent.isStopped = true;
\t\tif (cc != null) cc.enabled = false;
\t\tif (player != null) player.position = new Vector3(-73f, 4f, 144f);
\t\tif (player != null) player.LookAt(new Vector3(base.transform.position.x, player.position.y, base.transform.position.z));
\t\tif (cc != null) cc.enabled = true;
\t\tif (audioQueue != null && solitareScold != null) audioQueue.QueueAudio(solitareScold);
\t\tif (sb != null)
\t\t{
\t\t\tsb.RemoveSubtitle("*Whistle*");
\t\t\tif (solitareScold != null) sb.Add3DSubtitle("1 Year Solitary Confinement for You!", solitareScold.length, Color.white, base.transform);
\t\t}
\t\tif (solitareDoor != null) solitareDoor.LockDoor(1000000f);
\t\tcoolDown = 5f;
\t\tangry = false;
\t\tif (CrackHouseFastFind.Player() != null) CrackHouseFastFind.Player().enabled = true;
\t\tif (GameControllerScript.current.solitareCredits != null) GameControllerScript.current.solitareCredits.Init();
\t\tif (playerShirtSprites != null)
\t\t{
\t\t\tfor (int i = 0; i < playerShirtSprites.Length; i++)
\t\t\t{
\t\t\t\tif (playerShirtSprites[i] != null) playerShirtSprites[i].material = playerOrangeShirt;
\t\t\t}
\t\t}
\t}'''),
    ]
    principal_helpers = '''\tprivate bool AgentReady()
\t{
\t\treturn agent != null && agent.enabled && agent.isOnNavMesh;
\t}

\tprivate void SafeSetDestination(Vector3 pos)
\t{
\t\tif (AgentReady()) agent.SetDestination(pos);
\t}

\tprivate void SafeWarp(Vector3 pos)
\t{
\t\tif (agent != null && agent.enabled && agent.isOnNavMesh) agent.Warp(pos);
\t}

\tprivate void TryCatchVanmanNow()
\t{
\t\tGameControllerScript gc = GameControllerScript.current;
\t\tif (gc == null || gc.vanman == null || !gc.vanman.isKidnapped)
\t\t{
\t\t\tchaseVanman = false;
\t\t\treturn;
\t\t}
\t\tif ((gc.vanman.transform.position - base.transform.position).sqrMagnitude <= 49f)
\t\t{
\t\t\tCatchVanman();
\t\t\treturn;
\t\t}
\t\tif (player != null && (player.position - base.transform.position).sqrMagnitude <= 25f)
\t\t{
\t\t\tCatchVanman();
\t\t}
\t}

'''
    principal_snips = [
        ('\tprivate void OnTriggerStay(Collider other)\n\t{\n\t\tif (other.name == "Office Trigger")',
         '\tprivate void OnTriggerStay(Collider other)\n\t{\n\t\tif (other == null || GameControllerScript.current == null || GameControllerScript.current.vanman == null) return;\n\t\tif (other.name == "Office Trigger")'),
        ('\t\t\tagent.Warp(new Vector3(10f, 0f, 170f));\n\t\t\tagent.isStopped = true;',
         '\t\t\tSafeWarp(new Vector3(10f, 0f, 170f));\n\t\t\tif (AgentReady()) agent.isStopped = true;'),
        ('\t\t\tif (baldiScript.isActiveAndEnabled)', '\t\t\tif (baldiScript != null && baldiScript.isActiveAndEnabled)'),
    ]
    def fix_principal(src):
        return apply_methods(src, principal_methods, principal_snips, [('\tprivate void FixedUpdate()', principal_helpers)])
    try:
        patch_asm('PrincipalScript.cs', fix_principal)
    except Exception as exc:
        log('WARNING build26 PrincipalScript: %s' % exc); warn += 1

    # ------------------------------------------------------------ PlaytimeScript
    playtime_methods = [
        ('\tprivate void Start()', '''\tprivate void Start()
\t{
\t\tagent = GetComponent<NavMeshAgent>();
\t\taudioDevice = GetComponent<AudioSource>();
\t\tif (GameControllerScript.current != null)
\t\t{
\t\t\tgc = GameControllerScript.current;
\t\t}
\t\tWander();
\t\tif (agent != null && GameControllerScript.current != null && GameControllerScript.current.mode == "hard")
\t\t{
\t\t\tagent.acceleration *= 2f;
\t\t}
\t\tif (PlayerPrefs.GetFloat("i_see_you") == 1f && van != null)
\t\t{
\t\t\tvan.layer = ignoreRaycast;
\t\t}
\t}'''),
        ('\tprivate void Update()', '''\tprivate void Update()
\t{
\t\tif (coolDown > 0f)
\t\t{
\t\t\tcoolDown -= 1f * Time.deltaTime;
\t\t}
\t\tif (isKidnapped && kidnapTime > 1f)
\t\t{
\t\t\tkidnapTime -= 1f * Time.deltaTime;
\t\t\tif (gc != null && gc.player != null && gc.playerTransform != null)
\t\t\t{
\t\t\t\tif (gc.player.cc != null) gc.player.cc.enabled = false;
\t\t\t\tif (kidnapPos != null) gc.playerTransform.position = kidnapPos.position;
\t\t\t}
\t\t\tif ((CrackHouseMobileInput.GetKeyDown(KeyCode.W) || CrackHouseMobileInput.GetKeyDown(KeyCode.A) || CrackHouseMobileInput.GetKeyDown(KeyCode.S) || CrackHouseMobileInput.GetKeyDown(KeyCode.D)) && gotHammered)
\t\t\t{
\t\t\t\tkidnapTime = 0f;
\t\t\t}
\t\t\tif (kidnapTime <= 12f && GameControllerScript.current != null && GameControllerScript.current.chipfloke != null)
\t\t\t{
\t\t\t\tGameControllerScript.current.chipfloke.VanManCatch();
\t\t\t}
\t\t}
\t\telse if (isKidnapped)
\t\t{
\t\t\tisKidnapped = false;
\t\t\tif (gc != null && gc.playerTransform != null && dropoffPoint != null) gc.playerTransform.position = dropoffPoint.transform.position;
\t\t\tif (gc != null && gc.player != null && gc.player.cc != null) gc.player.cc.enabled = true;
\t\t\tplayCool = 15f;
\t\t}
\t\tif (playCool >= 0f)
\t\t{
\t\t\tplayCool -= Time.deltaTime;
\t\t}
\t}'''),
        ('\tprivate void FixedUpdate()', '''\tprivate void FixedUpdate()
\t{
\t\tif (agent == null || !agent.enabled || !agent.isOnNavMesh) return;
\t\tif (ps == null && GameControllerScript.current != null) ps = GameControllerScript.current.player;
\t\tif (ps == null) return;
\t\tif (!ps.jumpRope)
\t\t{
\t\t\tif (playCool <= 0f && gc != null && gc.player != null && player != null && !gc.player.inGas && ((base.transform.position - player.position).magnitude <= 80f) && CanSeePlayer())
\t\t\t{
\t\t\t\tplayerSeen = true;
\t\t\t\tTargetPlayer();
\t\t\t}
\t\t\telse if (playerSeen & (coolDown <= 0f))
\t\t\t{
\t\t\t\tplayerSeen = false;
\t\t\t\tWander();
\t\t\t}
\t\t\telse if ((agent.velocity.magnitude <= 1f) & (coolDown <= 0f))
\t\t\t{
\t\t\t\tWander();
\t\t\t}
\t\t\tjumpRopeStarted = false;
\t\t}
\t\telse if (!jumpRopeStarted)
\t\t{
\t\t\tagent.Warp(base.transform.position - base.transform.forward * 10f);
\t\t\tjumpRopeStarted = true;
\t\t\tagent.speed = 0f;
\t\t\tplayCool = 15f;
\t\t}
\t}'''),
        ('\tpublic void GetCaught()', '''\tpublic void GetCaught()
\t{
\t\tif (audioDevice != null && ohShit != null) audioDevice.PlayOneShot(ohShit);
\t\tif (sb != null && ohShit != null) sb.Add3DSubtitle("OH SHIT", ohShit.length, Color.gray, base.transform);
\t\tkidnapTime = 0f;
\t\tplayCool = 30f;
\t}'''),
        ('\tpublic void Wander()', '''\tpublic void Wander()
\t{
\t\tif (wanderer == null || wanderTarget == null || agent == null || !agent.enabled || !agent.isOnNavMesh) return;
\t\twanderer.GetNewTargetHallway();
\t\tagent.SetDestination(wanderTarget.position);
\t\tagent.speed = 35f;
\t\tplayerSpotted = false;
\t\taudVal = Mathf.RoundToInt(Random.Range(0f, 1f));
\t\tif (audioDevice != null && !audioDevice.isPlaying && aud_Random != null && audVal >= 0 && audVal < aud_Random.Length)
\t\t{
\t\t\tPlaySound(aud_Random[audVal]);
\t\t\tif (sb != null) sb.Add3DSubtitle("*Car Noises*", 2f, Color.white, base.transform);
\t\t}
\t\tcoolDown = 1f;
\t}'''),
        ('\tprivate void TargetPlayer()', '''\tprivate void TargetPlayer()
\t{
\t\tif (player == null || agent == null || !agent.enabled || !agent.isOnNavMesh) return;
\t\tagent.SetDestination(player.position);
\t\tagent.speed = 45f;
\t\tcoolDown = 0.2f;
\t\tif (!playerSpotted)
\t\t{
\t\t\tplayerSpotted = true;
\t\t\tPlaySound(aud_LetsPlay);
\t\t\tif (sb != null) sb.Add3DSubtitle("LETS PLAY", 1f, Color.white, base.transform);
\t\t}
\t}'''),
        ('\tpublic void gunhit()', '''\tpublic void gunhit()
\t{
\t\tif (playerSpotted || jumpRopeStarted || isKidnapped)
\t\t{
\t\t\tDisappoint();
\t\t\tif (isKidnapped)
\t\t\t{
\t\t\t\tif (gc != null && gc.playerTransform != null && dropoffPoint != null) gc.playerTransform.position = dropoffPoint.transform.position;
\t\t\t\tisKidnapped = false;
\t\t\t\tif (gc != null && gc.player != null && gc.player.cc != null) gc.player.cc.enabled = true;
\t\t\t\tplayCool = 15f;
\t\t\t\tkidnapTime = 0f;
\t\t\t}
\t\t\tif (gc != null && gc.player != null) gc.player.DeactivateJumpRope();
\t\t\tif (agent != null && agent.enabled && agent.isOnNavMesh) agent.speed = 30f;
\t\t\tplayCool = 15f;
\t\t\tjumpRopeStarted = false;
\t\t\tisKidnapped = false;
\t\t\tif (gc != null && gc.player != null && gc.player.cc != null) gc.player.cc.enabled = true;
\t\t\tplayCool = 15f;
\t\t\tkidnapTime = 0f;
\t\t}
\t}'''),
    ]
    def fix_playtime(src):
        return apply_methods(src, playtime_methods)
    try:
        patch_asm('PlaytimeScript.cs', fix_playtime)
    except Exception as exc:
        log('WARNING build26 PlaytimeScript: %s' % exc); warn += 1

    # ------------------------------------------------------------ FirstPrizeScript
    fp_methods = [
        ('\tprivate void Update()', '''\tprivate void Update()
\t{
\t\tif (agent == null || !agent.enabled || !agent.isOnNavMesh) return;
\t\tif (coolDown > 0f)
\t\t{
\t\t\tcoolDown -= 1f * Time.deltaTime;
\t\t}
\t\tif (autoBrakeCool > 0f)
\t\t{
\t\t\tautoBrakeCool -= 1f * Time.deltaTime;
\t\t}
\t\telse
\t\t{
\t\t\tagent.autoBraking = true;
\t\t}
\t\tangleDiff = Mathf.DeltaAngle(base.transform.eulerAngles.y, Mathf.Atan2(agent.steeringTarget.x - base.transform.position.x, agent.steeringTarget.z - base.transform.position.z) * 57.29578f);
\t\tif (crazyTime <= 0f)
\t\t{
\t\t\tif (Mathf.Abs(angleDiff) < 5f)
\t\t\t{
\t\t\t\tbase.transform.LookAt(new Vector3(agent.steeringTarget.x, base.transform.position.y, agent.steeringTarget.z));
\t\t\t\tagent.speed = currentSpeed;
\t\t\t}
\t\t\telse
\t\t\t{
\t\t\t\tbase.transform.Rotate(new Vector3(0f, turnSpeed * Mathf.Sign(angleDiff) * Time.deltaTime, 0f));
\t\t\t\tagent.speed = 0f;
\t\t\t}
\t\t}
\t\telse
\t\t{
\t\t\tagent.speed = 0f;
\t\t\tbase.transform.Rotate(new Vector3(0f, 180f * Time.deltaTime, 0f));
\t\t\tcrazyTime -= Time.deltaTime;
\t\t}
\t\tif (motorAudio != null) motorAudio.pitch = (agent.velocity.magnitude + 1f) * Time.timeScale;
\t}'''),
        ('\tprivate void FixedUpdate()', '''\tprivate void FixedUpdate()
\t{
\t\tif (agent == null || !agent.enabled || !agent.isOnNavMesh || player == null || gc == null || gc.player == null) return;
\t\tVector3 direction = player.position - base.transform.position;
\t\tif (!gc.player.inGas)
\t\t{
\t\t\tif (Physics.Raycast(base.transform.position, direction, out var hitInfo, float.PositiveInfinity, 769, QueryTriggerInteraction.Ignore) && hitInfo.transform != null && hitInfo.transform.tag == "Player")
\t\t\t{
\t\t\t\tif (!playerSeen && audioDevice != null && !audioDevice.isPlaying && aud_Found != null && aud_Found.Length > 0)
\t\t\t\t{
\t\t\t\t\tint num = Mathf.RoundToInt(Random.Range(0f, 1f));
\t\t\t\t\tif (aud_Found[num] != null) audioDevice.PlayOneShot(aud_Found[num]);
\t\t\t\t}
\t\t\t\telse if (!gc.player.inGas)
\t\t\t\t{
\t\t\t\t\tplayerSeen = true;
\t\t\t\t\tTargetPlayer();
\t\t\t\t\tcurrentSpeed = runSpeed;
\t\t\t\t}
\t\t\t}
\t\t\treturn;
\t\t}
\t\tcurrentSpeed = normSpeed;
\t\tif (playerSeen & (coolDown <= 0f))
\t\t{
\t\t\tif (audioDevice != null && !audioDevice.isPlaying && aud_Lost != null && aud_Lost.Length > 0)
\t\t\t{
\t\t\t\tint num2 = Mathf.RoundToInt(Random.Range(0f, 1f));
\t\t\t\tif (aud_Lost[num2] != null) audioDevice.PlayOneShot(aud_Lost[num2]);
\t\t\t}
\t\t\tplayerSeen = false;
\t\t\tWander();
\t\t}
\t\telse if ((agent.velocity.magnitude <= 1f) & (coolDown <= 0f) & ((base.transform.position - agent.destination).magnitude < 5f))
\t\t{
\t\t\tWander();
\t\t}
\t}'''),
        ('\tprivate void Wander()', '''\tprivate void Wander()
\t{
\t\tif (wanderer == null || wanderTarget == null || agent == null || !agent.enabled || !agent.isOnNavMesh) return;
\t\twanderer.GetNewTargetHallway();
\t\tagent.SetDestination(wanderTarget.position);
\t\thugAnnounced = false;
\t\tint num = Mathf.RoundToInt(Random.Range(0f, 9f));
\t\tif (audioDevice != null && !audioDevice.isPlaying & (num == 0) & (coolDown <= 0f) && aud_Random != null && aud_Random.Length > 0)
\t\t{
\t\t\tint num2 = Mathf.RoundToInt(Random.Range(0f, 1f));
\t\t\tif (aud_Random[num2] != null) audioDevice.PlayOneShot(aud_Random[num2]);
\t\t}
\t\tcoolDown = 2f;
\t}'''),
        ('\tprivate void TargetPlayer()', '''\tprivate void TargetPlayer()
\t{
\t\tif (player == null || agent == null || !agent.enabled || !agent.isOnNavMesh) return;
\t\tagent.SetDestination(player.position);
\t\tcoolDown = 0.5f;
\t}'''),
    ]
    def fix_firstprize(src):
        src = apply_methods(src, fp_methods)
        old = '\t\t\tagent.autoBraking = false;'
        if old in src:
            src = src.replace(old, '\t\t\tif (agent != null && agent.enabled && agent.isOnNavMesh) agent.autoBraking = false;', 1)
        return src
    try:
        patch_asm('FirstPrizeScript.cs', fix_firstprize)
    except Exception as exc:
        log('WARNING build26 FirstPrizeScript: %s' % exc); warn += 1

    # ------------------------------------------------------------ BaldiScript
    baldi_helpers = '''\tprivate CinemachineVirtualCamera cachedCam0;
\tprivate CinemachineVirtualCamera cachedCam1;

\tprivate bool AgentReady()
\t{
\t\treturn agent != null && agent.enabled && agent.isOnNavMesh;
\t}

\tprivate void SafeSetDestination(Vector3 pos)
\t{
\t\tif (AgentReady()) agent.SetDestination(pos);
\t}

\tprivate CinemachineVirtualCamera GetCachedCamera(int index)
\t{
\t\tGameControllerScript gc = GameControllerScript.current;
\t\tif (gc == null || gc.player == null || gc.player.playerCameras == null || index < 0 || index >= gc.player.playerCameras.Length) return null;
\t\tGameObject t = gc.player.playerCameras[index];
\t\tif (t == null) return null;
\t\tif (index == 0)
\t\t{
\t\t\tif (cachedCam0 == null) cachedCam0 = t.GetComponent<CinemachineVirtualCamera>();
\t\t\treturn cachedCam0;
\t\t}
\t\tif (cachedCam1 == null) cachedCam1 = t.GetComponent<CinemachineVirtualCamera>();
\t\treturn cachedCam1;
\t}

'''
    def fix_baldi(src):
        src = apply_methods(src, [], [], [
            ('\tprivate void Wander()', baldi_helpers),
        ])
        reps = [
            ('\tprivate void FixedUpdate()\n\t{\n\t\tVector3 direction = GameControllerScript.current.player.transform.position - base.transform.position;',
             '\tprivate void FixedUpdate()\n\t{\n\t\tif (agent == null || GameControllerScript.current == null || GameControllerScript.current.player == null) return;\n\t\tVector3 direction = GameControllerScript.current.player.transform.position - base.transform.position;'),
            ('agent.speed = speed;', 'if (AgentReady()) agent.speed = speed;'),
            ('agent.speed = 0f;', 'if (AgentReady()) agent.speed = 0f;'),
            ('agent.SetDestination(wanderTarget.position);', 'SafeSetDestination(wanderTarget.position);'),
            ('agent.SetDestination(GameControllerScript.current.player.transform.position);',
             'if (GameControllerScript.current != null && GameControllerScript.current.player != null) SafeSetDestination(GameControllerScript.current.player.transform.position);'),
            ('GameControllerScript.current.mrBeast.agent.SetDestination(soundLocation);',
             'if (GameControllerScript.current.mrBeast != null && GameControllerScript.current.mrBeast.agent != null && GameControllerScript.current.mrBeast.agent.enabled && GameControllerScript.current.mrBeast.agent.isOnNavMesh) GameControllerScript.current.mrBeast.agent.SetDestination(soundLocation);'),
            ('\t\t\t\tagent.SetDestination(soundLocation);', '\t\t\t\tSafeSetDestination(soundLocation);'),
            ('&& hitInfo.transform.tag == "Player")', '&& hitInfo.transform != null && hitInfo.transform.tag == "Player")'),
            ('''\t\t\t\tif (SettingsManager.DynamicFOV == 2f && !GameControllerScript.current.player.gameOver)
\t\t\t\t{
\t\t\t\t\tGameControllerScript.current.player.playerCameras[0].GetComponent<CinemachineVirtualCamera>().m_Lens.FieldOfView += 50f;
\t\t\t\t}
\t\t\t\tGameControllerScript.current.player.playerCameras[1].GetComponent<CinemachineVirtualCamera>().m_Lens.FieldOfView += 50f;
\t\t\t}
\t\t}
\t\telse if (!db && playedAudio)
\t\t{
\t\t\tplayedAudio = false;
\t\t}
\t\tif (GameControllerScript.current.player.playerCameras[1].GetComponent<CinemachineVirtualCamera>().m_Lens.FieldOfView > SettingsManager.FOV)
\t\t{
\t\t\tGameControllerScript.current.player.playerCameras[1].GetComponent<CinemachineVirtualCamera>().m_Lens.FieldOfView -= 5f;
\t\t}''',
             '''\t\t\t\tif (SettingsManager.DynamicFOV == 2f && !GameControllerScript.current.player.gameOver)
\t\t\t\t{
\t\t\t\t\tCinemachineVirtualCamera c0 = GetCachedCamera(0);
\t\t\t\t\tif (c0 != null) c0.m_Lens.FieldOfView += 50f;
\t\t\t\t}
\t\t\t\tCinemachineVirtualCamera c1a = GetCachedCamera(1);
\t\t\t\tif (c1a != null) c1a.m_Lens.FieldOfView += 50f;
\t\t\t}
\t\t}
\t\telse if (!db && playedAudio)
\t\t{
\t\t\tplayedAudio = false;
\t\t}
\t\tCinemachineVirtualCamera c1 = GetCachedCamera(1);
\t\tif (c1 != null && c1.m_Lens.FieldOfView > SettingsManager.FOV)
\t\t{
\t\t\tc1.m_Lens.FieldOfView -= 5f;
\t\t}'''),
        ]
        for old, new in reps:
            if old not in src:
                raise ValueError('baldi snippet missing: ' + old[:50].replace('\n', '\\n'))
            src = src.replace(old, new)
        return src
    try:
        patch_asm('BaldiScript.cs', fix_baldi)
    except Exception as exc:
        log('WARNING build26 BaldiScript: %s' % exc); warn += 1

    # ------------------------------------------------------------ PlayerScript proximity cache
    player_helpers = '''\tprivate Collider[] vanmanColliders;
\tprivate PlaytimeScript vanmanColliderOwner;
\tprivate Collider[] dtPlaytimeColliders;
\tprivate DTPlaytimeScript dtPlaytimeColliderOwner;

\tprivate Collider[] GetVanManColliders(PlaytimeScript p)
\t{
\t\tif (p == null) return null;
\t\tif (vanmanColliderOwner != p || vanmanColliders == null)
\t\t{
\t\t\tvanmanColliderOwner = p;
\t\t\tvanmanColliders = p.GetComponentsInChildren<Collider>(true);
\t\t}
\t\treturn vanmanColliders;
\t}

\tprivate Collider[] GetDTPlaytimeColliders(DTPlaytimeScript p)
\t{
\t\tif (p == null) return null;
\t\tif (dtPlaytimeColliderOwner != p || dtPlaytimeColliders == null)
\t\t{
\t\t\tdtPlaytimeColliderOwner = p;
\t\t\tdtPlaytimeColliders = p.GetComponentsInChildren<Collider>(true);
\t\t}
\t\treturn dtPlaytimeColliders;
\t}

'''
    def fix_player(src):
        reps = [
            ('\t\tVector3 p = base.transform.position;\n\t\tCollider[] cols = gc.vanman.GetComponentsInChildren<Collider>(true);',
             '\t\tVector3 p = base.transform.position;\n\t\tif ((gc.vanman.transform.position - p).sqrMagnitude > 400f) return;\n\t\tCollider[] cols = GetVanManColliders(gc.vanman);\n\t\tif (cols == null) return;'),
            ('\t\tVector3 p = base.transform.position;\n\t\tCollider[] cols = gc.bcm.playtime.GetComponentsInChildren<Collider>(true);',
             '\t\tVector3 p = base.transform.position;\n\t\tif ((gc.bcm.playtime.transform.position - p).sqrMagnitude > 400f) return;\n\t\tCollider[] cols = GetDTPlaytimeColliders(gc.bcm.playtime);\n\t\tif (cols == null) return;'),
        ]
        for old, new in reps:
            if old not in src:
                raise ValueError('player snippet missing')
            src = src.replace(old, new, 1)
        marker = '\tpublic void ActivateJumpRope()'
        if marker not in src:
            raise ValueError('player marker missing')
        src = src.replace(marker, player_helpers + marker, 1)
        return src
    try:
        patch_asm('PlayerScript.cs', fix_player)
    except Exception as exc:
        log('WARNING build26 PlayerScript: %s' % exc); warn += 1

    # ------------------------------------------------------------ Rank scene full-width backdrop
    rank_path = os.path.join(assets, 'Scenes', 'Pizza Tower Rank.unity')
    s = read(rank_path)
    if s:
        changed = 0
        for go in ('80', '96'):
            pat = re.compile(r'(--- !u!224 &\d+\r?\nRectTransform:\r?\n(?:(?!--- !u!).)*?m_GameObject: \{fileID: ' + go + r'\}(?:(?!--- !u!).)*?m_SizeDelta: \{x: )1280(, y: 720\})', re.S)
            ns, n = pat.subn(r'\g<1>1800\g<2>', s, count=1)
            if n:
                s = ns
                changed += n
        if changed:
            write(rank_path, s)
        log('build26 rank backdrop full-width rects: %d' % changed)
        if changed != 2:
            warn += 1
    else:
        log('WARNING build26 missing Pizza Tower Rank scene')
        warn += 1

    log('build26 warnings=%d' % warn)
    return warn
