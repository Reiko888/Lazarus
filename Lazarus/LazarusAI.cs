using GameNetcodeStuff;
using System.Collections;
using Unity.Netcode;
using UnityEngine;

namespace Lazarus
{
    public class LazarusAI : EnemyAI
    {
        [Header("Audio")]
        public AudioClip[] roamingNoises;
        public AudioClip[] painNoises;
        public AudioClip[] deathNoises;
        public AudioClip[] humanPainNoises;
        public AudioClip zombiebreathing;
        public AudioClip humanbreathing;
        public AudioClip defibNoise;
        public AudioSource breathingAudio;
        public AudioClip hitSpark;
        public AudioClip[] hitFlesh;
        public AudioSource bodyNoises;


        [Header("Level Materials")]
        public Material lvl1mat;
        public Material lvl2mat;
        public Material lvl3mat;
        public Material lvl4mat;
        public Material eyeMat;

        [Header("Particle Systems")]
        public ParticleSystem zombieRot;
        public ParticleSystem resurrectVFX;
        public ParticleSystem hitVFX;

        public AISearchRoutine zombSearch;
        private System.Random enemyRandom;
        private float deathTime;
        private float timeSinceLastAttack;
        private float randomGroanTimer;
        private bool chooseDeathAnim = false;
        private float naturalDeathTimer;
        private int previousState;
        private float alphaTimer;
        private Vector3 mainEntrancePosition;
        private float timeAtLastUsingEntrance;
        private DoorLock[] cachedDoors;
        private EntranceTeleport[] allTeleports;
        private bool isResurrecting = false;
        private float doorInterval;

        public SkinnedMeshRenderer skinRenderer;

        private int startHP;
        private int lvl2HP;
        private int lvl3HP;

        private float lvl1NaturalDeathTimer;
        private float lvl2NaturalDeathTimer;
        private float lvl3NaturalDeathTimer;

        private float lvl1Speed;
        private float lvl2Speed;
        private float lvl3Speed;
        private float lvl4Speed;

        private float lvl1PlayDeadDuration;
        private float lvl2PlayDeadDuration;
        private float lvl3PlayDeadDuration;

        private int lvl1Damage;
        private int lvl2Damage;
        private int lvl3Damage;
        private int lvl4Damage;
        private int lvlDamageCurrent;

        private float lvl1doorspeedMult;
        private float lvl2doorspeedMult;
        private float lvl3doorspeedMult;
        private float lvl4doorspeedMult;

        private float lostLOSTimer = 0f;
        private Vector3 lastSeenPlayerPos;


        //States
        //0- Level 1 - maximum decayed
        //1 - playing dead
        //2 - level 2
        //3 - level 3
        //4 - level 4


        public override void Start()
        {
            base.Start();
            startHP = ModContentHandler.Instance.lazarusEnemyAssets.GetConfig<int>("Level 1 HP").Value;
            lvl2HP = ModContentHandler.Instance.lazarusEnemyAssets.GetConfig<int>("Level 2 HP").Value;
            lvl3HP = ModContentHandler.Instance.lazarusEnemyAssets.GetConfig<int>("Level 3 HP").Value;
            lvl1NaturalDeathTimer = ModContentHandler.Instance.lazarusEnemyAssets.GetConfig<float>("Level 1 Natural death timer").Value;
            lvl2NaturalDeathTimer = ModContentHandler.Instance.lazarusEnemyAssets.GetConfig<float>("Level 2 Natural death timer").Value;
            lvl3NaturalDeathTimer = ModContentHandler.Instance.lazarusEnemyAssets.GetConfig<float>("Level 3 Natural death timer").Value;
            lvl1Speed = ModContentHandler.Instance.lazarusEnemyAssets.GetConfig<float>("Level 1 speed").Value;
            lvl2Speed = ModContentHandler.Instance.lazarusEnemyAssets.GetConfig<float>("Level 2 speed").Value;
            lvl3Speed = ModContentHandler.Instance.lazarusEnemyAssets.GetConfig<float>("Level 3 speed").Value;
            lvl4Speed = ModContentHandler.Instance.lazarusEnemyAssets.GetConfig<float>("Level 4 speed").Value;
            lvl1PlayDeadDuration = ModContentHandler.Instance.lazarusEnemyAssets.GetConfig<float>("Level 1 death duration").Value;
            lvl2PlayDeadDuration = ModContentHandler.Instance.lazarusEnemyAssets.GetConfig<float>("Level 2 death duration").Value;
            lvl3PlayDeadDuration = ModContentHandler.Instance.lazarusEnemyAssets.GetConfig<float>("Level 3 death duration").Value;
            lvl1Damage = ModContentHandler.Instance.lazarusEnemyAssets.GetConfig<int>("Level 1 damage").Value;
            lvl2Damage = ModContentHandler.Instance.lazarusEnemyAssets.GetConfig<int>("Level 2 damage").Value;
            lvl3Damage = ModContentHandler.Instance.lazarusEnemyAssets.GetConfig<int>("Level 3 damage").Value;
            lvl4Damage = ModContentHandler.Instance.lazarusEnemyAssets.GetConfig<int>("Level 4 damage").Value;
            lvl1doorspeedMult = ModContentHandler.Instance.lazarusEnemyAssets.GetConfig<float>("Level 1 door opening speed multiplier").Value;
            lvl2doorspeedMult = ModContentHandler.Instance.lazarusEnemyAssets.GetConfig<float>("Level 2 door opening speed multiplier").Value;
            lvl3doorspeedMult = ModContentHandler.Instance.lazarusEnemyAssets.GetConfig<float>("Level 3 door opening speed multiplier").Value;
            lvl4doorspeedMult = ModContentHandler.Instance.lazarusEnemyAssets.GetConfig<float>("Level 4 door opening speed multiplier").Value;

            enemyRandom = new System.Random(StartOfRound.Instance.randomMapSeed + thisEnemyIndex);
            enemyHP = startHP;
            deathTime = lvl1PlayDeadDuration;
            lvlDamageCurrent = lvl1Damage;
            breathingAudio.clip = zombiebreathing;
            breathingAudio.Play();
            cachedDoors = UnityEngine.Object.FindObjectsOfType<DoorLock>();
            GetAINodes();
            isOutside = base.transform.position.y > -80f;
            mainEntrancePosition = RoundManager.FindMainEntrancePosition(getTeleportPosition: true, isOutside);
            if (isOutside)
            {
                if (allAINodes == null || allAINodes.Length == 0)
                {
                    allAINodes = GameObject.FindGameObjectsWithTag("OutsideAINode");
                }
            }
            else if (allAINodes == null || allAINodes.Length == 0)
            {
                allAINodes = GameObject.FindGameObjectsWithTag("AINode");
            }
            openDoorSpeedMultiplier = lvl1doorspeedMult;
            zombieRot.Play();
        }

        public override void Update()
        {
            base.Update();
            if (IsOwner)
            {
                timeSinceLastAttack += Time.deltaTime;

                naturalDeathTimer += Time.deltaTime;
                doorInterval+= Time.deltaTime;

                if (currentBehaviourStateIndex == 0)
                {
                    if (naturalDeathTimer >= lvl1NaturalDeathTimer)
                    {
                        killEnemyFakeServerRpc();
                        naturalDeathTimer = 0f;
                    }
                }
                if (currentBehaviourStateIndex == 2)
                {
                    if (naturalDeathTimer >= lvl2NaturalDeathTimer)
                    {
                        killEnemyFakeServerRpc();
                        naturalDeathTimer = 0f;
                    }
                }
                if (currentBehaviourStateIndex == 3)
                {
                    if (naturalDeathTimer >= lvl3NaturalDeathTimer)
                    {
                        killEnemyFakeServerRpc();
                        naturalDeathTimer = 0f;
                    }
                }

            }
            if (currentBehaviourStateIndex != 1 && currentBehaviourStateIndex != 4)
            {
                alphaTimer += Time.deltaTime;
                if (alphaTimer > 5)
                {
                    alphaTimer = 0;
                    float randomNum = UnityEngine.Random.Range(1, 10);
                    if (randomNum > 6)
                    {
                        StartCoroutine(playWithAlpha());
                    }
                }
            }


            creatureAnimator.SetBool("isStunned", stunNormalizedTimer >= 0f);
            if (stunNormalizedTimer >= 0f)
            {
                agent.speed = 0f;
                Plugin.Logger.LogInfo("  Zombie has been stunned");
            }

            bool isBashingDoor = false;

            if (cachedDoors != null && currentBehaviourStateIndex != 1 && doorInterval>0.2f)
            {
                float bashRangeSq = 5f;
                doorInterval = 0f;
                for (int i = 0; i < cachedDoors.Length; i++)
                {
                    DoorLock door = cachedDoors[i];
                    if (door == null || door.isLocked) continue;

                    if ((transform.position - door.transform.position).sqrMagnitude < bashRangeSq)
                    {
                        AnimatedObjectTrigger doorSwing = door.GetComponent<AnimatedObjectTrigger>();
                        if (doorSwing != null && !doorSwing.boolValue)
                        {
                            isBashingDoor = true;
                            break;
                        }
                    }
                }
            }

            creatureAnimator.SetBool("isBashing", isBashingDoor);
            if (isBashingDoor)
            {
                agent.speed = 0f;
            }

            if (currentBehaviourStateIndex != 1)
            {
                randomGroanTimer += Time.deltaTime;
                if (randomGroanTimer > 5)
                {
                    randomGroanTimer = 0;
                    float random = UnityEngine.Random.Range(1, 10);
                    if (random > 5)
                    {
                        Plugin.Logger.LogDebug($"  Playing random groan SFX");
                        if (currentBehaviourStateIndex == 0 || currentBehaviourStateIndex == 2)
                        {
                            creatureSFX.PlayOneShot(roamingNoises[enemyRandom.Next(0, roamingNoises.Length)]);
                        }
                        if (currentBehaviourStateIndex == 3 || currentBehaviourStateIndex == 4)
                        {
                            creatureSFX.PlayOneShot(humanPainNoises[enemyRandom.Next(0, humanPainNoises.Length)]);
                        }
                    }
                }
            }
        }

        public override void DoAIInterval()
        {
            base.DoAIInterval();

            switch (currentBehaviourStateIndex)
            {
                case 0:
                    agent.speed = lvl1Speed;
                    HandlePlayerChase();
                    
                    break;
                case 1:
                    agent.speed = 0f;
                    moveTowardsDestination = false;
                    break;
                case 2:
                    openDoorSpeedMultiplier = lvl2doorspeedMult;
                    deathTime = lvl2PlayDeadDuration;
                    agent.speed = lvl2Speed;
                    lvlDamageCurrent = lvl2Damage;
                    HandlePlayerChase();
                    break;
                case 3:
                    openDoorSpeedMultiplier = lvl3doorspeedMult;
                    deathTime = lvl3PlayDeadDuration;
                    agent.speed = lvl3Speed;
                    lvlDamageCurrent = lvl3Damage;
                    HandlePlayerChase();
                    break;
                case 4:
                    openDoorSpeedMultiplier = lvl4doorspeedMult;
                    agent.speed = lvl4Speed;
                    lvlDamageCurrent = lvl4Damage;
                    enemyType.canDie = false;

                    HandlePlayerChase();

                    EntranceTeleport currentDoor = GetClosestDoorToLazarus();
                    if (currentDoor != null && Vector3.Distance(base.transform.position, currentDoor.transform.position) < 2.5f)
                    {
                        if (Time.realtimeSinceStartup - timeAtLastUsingEntrance > 3f)
                        {
                            EntranceTeleport exitDoor = GetCorrespondingDoor(currentDoor);
                            if (exitDoor != null)
                            {
                                Vector3 targetPos = (exitDoor.entrancePoint != null) ? exitDoor.entrancePoint.position : exitDoor.transform.position;
                                TeleportEnemyAndSync(targetPos, !isOutside);
                                return;
                            }
                        }
                    }
                    break;


            }

        }

        private void HandlePlayerChase()
        {
            if (isResurrecting) return;
            if (targetPlayer == null)
            {
                lostLOSTimer = 0f;
                if (TargetClosestPlayer(bufferDistance: 4f, requireLineOfSight: true))
                {
                    StopSearch(zombSearch);
                    ChangeOwnershipOfEnemy(targetPlayer.actualClientId);
                    SetMovingTowardsTargetPlayer(targetPlayer);
                }
                else if (!zombSearch.inProgress)
                {
                    StartSearch(base.transform.position, zombSearch);
                }
                return;
            }

            if (targetPlayer.isPlayerDead || (targetPlayer.isInsideFactory == isOutside))
            {
                targetPlayer = null;
                movingTowardsTargetPlayer = false;
                lostLOSTimer = 0f;
                StartSearch(base.transform.position, zombSearch);
                return;
            }

            if (CheckLineOfSightForPlayer(70f, 60) == targetPlayer)
            {
                lostLOSTimer = 0f;
                lastSeenPlayerPos = targetPlayer.transform.position;
                if (!movingTowardsTargetPlayer)
                {
                    SetMovingTowardsTargetPlayer(targetPlayer);
                }
            }
            else
            {
                lostLOSTimer += AIIntervalTime;

                if (lostLOSTimer >= 3.5f)
                {
                    targetPlayer = null;
                    movingTowardsTargetPlayer = false;
                    lostLOSTimer = 0f;
                    StartSearch(lastSeenPlayerPos, zombSearch);
                }
            }
        }

        private EntranceTeleport GetClosestDoorToLazarus()
        {
            if (allTeleports == null || allTeleports.Length == 0)
            {
                allTeleports = UnityEngine.Object.FindObjectsOfType<EntranceTeleport>();
            }

            EntranceTeleport closestDoor = null;
            float minDist = float.MaxValue;

            foreach (EntranceTeleport door in allTeleports)
            {
                if (door.isEntranceToBuilding == this.isOutside)
                {
                    float dist = Vector3.Distance(transform.position, door.transform.position);
                    if (dist < minDist)
                    {
                        minDist = dist;
                        closestDoor = door;
                    }
                }
            }
            return closestDoor;
        }

        private EntranceTeleport GetCorrespondingDoor(EntranceTeleport currentDoor)
        {
            if (currentDoor == null) return null;

            if (allTeleports == null || allTeleports.Length == 0)
            {
                allTeleports = UnityEngine.Object.FindObjectsOfType<EntranceTeleport>();
            }

            foreach (EntranceTeleport door in allTeleports)
            {
                if (door.entranceId == currentDoor.entranceId && door.isEntranceToBuilding != currentDoor.isEntranceToBuilding)
                {
                    return door;
                }
            }
            return null;
        }

        private void TeleportEnemyAndSync(Vector3 pos, bool setOutside)
        {
            if (base.IsOwner)
            {
                TeleportEnemy(pos, setOutside);
                TeleportEnemyServerRpc(pos, setOutside);
            }
        }

        [ServerRpc]
        public void TeleportEnemyServerRpc(Vector3 pos, bool setOutside)
        {
            TeleportEnemyClientRpc(pos, setOutside);
        }

        [ClientRpc]
        public void TeleportEnemyClientRpc(Vector3 pos, bool setOutside)
        {
            if (!base.IsOwner)
            {
                TeleportEnemy(pos, setOutside);
            }
        }

        private void TeleportEnemy(Vector3 pos, bool setOutside)
        {
            timeAtLastUsingEntrance = Time.realtimeSinceStartup;
            if (base.IsOwner)
            {
                agent.enabled = false;
                base.transform.position = pos;
                agent.enabled = true;
            }
            else
            {
                base.transform.position = pos;
            }
            serverPosition = pos;
            SetEnemyOutside(setOutside);
            mainEntrancePosition = RoundManager.FindMainEntrancePosition(getTeleportPosition: true, isOutside);

            EntranceTeleport entranceTeleport = RoundManager.FindMainEntranceScript(setOutside);
            if (entranceTeleport != null && entranceTeleport.doorAudios != null && entranceTeleport.doorAudios.Length != 0)
            {
                entranceTeleport.entrancePointAudio.PlayOneShot(entranceTeleport.doorAudios[0]);
                WalkieTalkie.TransmitOneShotAudio(entranceTeleport.entrancePointAudio, entranceTeleport.doorAudios[0]);
            }
        }

        public override void SetEnemyOutside(bool outside = false)
        {
            base.SetEnemyOutside(outside);
            mainEntrancePosition = RoundManager.FindMainEntrancePosition(getTeleportPosition: true, isOutside);
            if (zombSearch.inProgress)
            {
                StopSearch(zombSearch);
            }
        }

        [ServerRpc(RequireOwnership = false)]
        private void killEnemyFakeServerRpc()
        {
            fakeKillEnemy();
        }

        private void fakeKillEnemy()
        {
            if (!IsServer) return;
            if (currentBehaviourStateIndex == 1) return; // already dead
            ChangeOwnershipOfEnemy(StartOfRound.Instance.allPlayerScripts[0].actualClientId);
            previousState = currentBehaviourStateIndex;
            if (currentBehaviourStateIndex != 4)
            {
                SwitchToBehaviourState(1);
                string deathAnim = (enemyRandom.Next(0, 2) == 0) ? "death1" : "death2";
                fakeDeathSequenceClientRpc(deathTime, deathAnim);
            }
        }

        [ClientRpc]
        private void fakeDeathSequenceClientRpc(float deathTime, string deathAnim)
        {
            StartCoroutine(playDead(deathTime, deathAnim));
            breathingAudio.Stop();
        }

        private IEnumerator playDead(float deathTime, string deathAnim)
        {
            isResurrecting = true;
            targetPlayer = null;
            movingTowardsTargetPlayer = false;
            creatureAnimator.SetBool(deathAnim, true);
            creatureSFX.PlayOneShot(deathNoises[enemyRandom.Next(0, deathNoises.Length)]);
            float totalDissolveTime = 6.0f;
            float deadWaitTime = Mathf.Max(0.5f, deathTime - totalDissolveTime);
            yield return new WaitForSeconds(deadWaitTime);

            if (IsServer)
            {
                int nextLvl = 2;
                if (previousState == 0) nextLvl = 2;
                else if (previousState == 2) nextLvl = 3;
                else if (previousState == 3) nextLvl = 4;

                TriggerSkinTransitionClientRpc(nextLvl);
            }
            yield return new WaitForSeconds(deathTime - deadWaitTime);

            creatureVoice.PlayOneShot(defibNoise);
            resurrectVFX.Play();
            creatureAnimator.SetBool(deathAnim, false);
            naturalDeathTimer = 0f;

            yield return new WaitForSeconds(4f); // standm up getup delay

            if (IsServer)
            {
                SetState();
            }

            if (currentBehaviourStateIndex == 2)
            {
                creatureAnimator.SetTrigger("lvl2Walk");
                breathingAudio.Play();

            }
            if (currentBehaviourStateIndex == 3)
            {
                creatureAnimator.SetTrigger("lvl3Walk");
                breathingAudio.clip = humanbreathing;
                breathingAudio.Play();
                zombieRot.Stop();
            }
            if (currentBehaviourStateIndex == 4)
            {
                creatureAnimator.SetTrigger("lvl4Walk");
                breathingAudio.Play();
                zombieRot.Stop();
            }
            moveTowardsDestination = true;
            isResurrecting = false;
        }

        private void SetState()
        {
            if (!IsServer) return;

            if (previousState == 0)
            {
                SwitchToBehaviourState(2);
                enemyHP = lvl2HP;

            }
            else if (previousState == 2)
            {
                SwitchToBehaviourState(3);
                enemyHP = lvl3HP;
            }
            else if (previousState == 3)
            {
                SwitchToBehaviourState(4);

            }
        }


        public override void OnCollideWithPlayer(Collider other)
        {
            if (isEnemyDead)
            {
                return;
            }
            if (!other.gameObject.GetComponent<PlayerControllerB>())
            {
                return;
            }
            if (currentBehaviourStateIndex == 1) return;
            Plugin.Logger.LogDebug("  Zombie collided with player: " + other.gameObject.name);
            base.OnCollideWithPlayer(other);
            if (!(timeSinceLastAttack < 2f))
            {
                PlayerControllerB playerControllerB = MeetsStandardPlayerCollisionConditions(other);
                if (playerControllerB != null)
                {
                    timeSinceLastAttack = 0f;

                    playerControllerB.DamagePlayer(lvlDamageCurrent, hasDamageSFX: true, callRPC: true, CauseOfDeath.Bludgeoning);
                    PlayAttackAnimationServerRpc();

                    if (GameNetworkManager.Instance.localPlayerController != null)
                    {
                        GameNetworkManager.Instance.localPlayerController.JumpToFearLevel(1f);
                    }
                }
            }
        }

        [ServerRpc(RequireOwnership = false)]
        private void PlayAttackAnimationServerRpc()
        {
            PlayAttackAnimationClientRpc();
        }

        [ClientRpc]
        private void PlayAttackAnimationClientRpc()
        {
            creatureAnimator.SetTrigger("attack");
        }

        public override void HitEnemy(int force = 1, PlayerControllerB playerWhoHit = null, bool playHitSFX = false, int hitID = -1)
        {
            if (isEnemyDead || currentBehaviourStateIndex == 1 || currentBehaviourStateIndex == 4) return;

            base.HitEnemy(force, playerWhoHit, playHitSFX, hitID);

            this.enemyHP -= force;

            if (this.enemyHP <= 0)
            {
                killEnemyFakeServerRpc();
            }
            else if (IsServer)
            {
                TakeDamageClientRpc();
            }
        }

        [ClientRpc]
        private void TakeDamageClientRpc()
        {
            creatureAnimator.SetTrigger("hurt");
            hitVFX.Play();
            creatureVoice.PlayOneShot(hitSpark);
            bodyNoises.PlayOneShot(hitFlesh[enemyRandom.Next(0, hitFlesh.Length)]);

            if (currentBehaviourStateIndex == 0 || currentBehaviourStateIndex == 2)
            {
                creatureSFX.PlayOneShot(painNoises[enemyRandom.Next(0, painNoises.Length)]);
            }
            if (currentBehaviourStateIndex == 3 || currentBehaviourStateIndex == 4)
            {
                creatureSFX.PlayOneShot(humanPainNoises[enemyRandom.Next(0, humanPainNoises.Length)]);
            }
            Plugin.Logger.LogDebug($"  Zombie has been hurt :(");
        }

        [ClientRpc]
        private void TriggerSkinTransitionClientRpc(int targetLevel)
        {
            Material targetMat = lvl1mat;
            if (targetLevel == 2) targetMat = lvl2mat;
            else if (targetLevel == 3) targetMat = lvl3mat;
            else if (targetLevel == 4) targetMat = lvl4mat;
            StopCoroutine("TransitionSkinRoutine");
            StartCoroutine(TransitionSkinRoutine(targetMat));
        }

        private IEnumerator TransitionSkinRoutine(Material targetMaterial)
        {
            Material fromSkinMat = skinRenderer.material;
            float elapsed = 0f;
            float dissolveDuration = 3.0f;
            while (elapsed < dissolveDuration)
            {
                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / dissolveDuration);
                float cutoff = Mathf.Lerp(0.01f, 0.8f, progress);

                fromSkinMat.SetFloat("_AlphaCutoff", cutoff);
                eyeMat.SetFloat("_AlphaCutoff", cutoff);

                yield return null;
            }
            fromSkinMat.SetFloat("_AlphaCutoff", 0.8f);
            eyeMat.SetFloat("_AlphaCutoff", 0.8f);

            Material toSkinMat = new Material(targetMaterial);
            toSkinMat.SetFloat("_AlphaCutoff", 0.8f);
            skinRenderer.material = toSkinMat;

            elapsed = 0f;
            while (elapsed < dissolveDuration)
            {
                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / dissolveDuration);
                float cutoff = Mathf.Lerp(0.8f, 0.01f, progress);

                toSkinMat.SetFloat("_AlphaCutoff", cutoff);
                eyeMat.SetFloat("_AlphaCutoff", cutoff);

                yield return null;
            }
            toSkinMat.SetFloat("_AlphaCutoff", 0.01f);
            eyeMat.SetFloat("_AlphaCutoff", 0.01f);
        }

        private IEnumerator playWithAlpha()
        {
            Material material = skinRenderer.material;
            float elapsed = 0f;
            float dissolveDuration = 4.0f;
            while (elapsed < dissolveDuration)
            {
                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / dissolveDuration);
                float cutoff = Mathf.Lerp(0.01f, 0.3f, progress);

                material.SetFloat("_AlphaCutoff", cutoff);
                eyeMat.SetFloat("_AlphaCutoff", cutoff);

                yield return null;
            }
            material.SetFloat("_AlphaCutoff", 0.3f);
            eyeMat.SetFloat("_AlphaCutoff", 0.3f);
            elapsed = 0f;
            while (elapsed < dissolveDuration)
            {
                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / dissolveDuration);
                float cutoff = Mathf.Lerp(0.3f, 0.01f, progress);

                material.SetFloat("_AlphaCutoff", cutoff);
                eyeMat.SetFloat("_AlphaCutoff", cutoff);

                yield return null;
            }
            material.SetFloat("_AlphaCutoff", 0.01f);
            eyeMat.SetFloat("_AlphaCutoff", 0.01f);
        }

    }
}
