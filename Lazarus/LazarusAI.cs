using GameNetcodeStuff;
using System.Collections;
using Unity.Netcode;
using UnityEngine;

namespace Lazarus
{
    public class LazarusAI : EnemyAI
    {
        public GameObject electricityPrefab;
        private GameObject currentElectricityPrefab;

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
        public AudioClip strangulation;
        public AudioClip humanDeath;
        public AudioClip[] chargeGrunt;
        public AudioSource footsteps;

        [Header("Level Materials")]
        public Material lvl1mat;
        public Material lvl2mat;
        public Material lvl3mat;
        public Material lvl4mat;
        public Material eyeMat;
        public Material[] overallsArray;

        [Header("Particle Systems")]
        public ParticleSystem zombieRot;
        public ParticleSystem resurrectVFX;
        public ParticleSystem hitVFX;
        public ParticleSystem armElectric;

        public AISearchRoutine zombSearch;
        public Transform grabPos;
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
        private bool serverIsGrabbing = false;
        private bool hasStartedKillAnim = false;
        private bool isExecutingKill = false;
        private PlayerControllerB targetPlayerHolder;
        private Coroutine killPlayerCoroutine;
        private Coroutine chargeCoroutine;
        private Coroutine shockCoroutine;
        private float killCooldown;
        private bool isCharging = false;
        private float currentChargeSpeed;
        private float maxChargeSpeed;
        private float chargeRampRate;
        private bool hasCollidedDuringCharge = false;
        private bool isChargeRecovering = false;
        private bool isCastingElectric = false;
        private float dashDuration;
        private float electricAttackCooldown;
        private float grabAttackCooldown;
        

        [Header("Renderers")]
        public SkinnedMeshRenderer skinRenderer;
        public SkinnedMeshRenderer overallsRenderer;


        private Color baseEyeColor;
        private Color baseSkinEmis;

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
        private float seeingPlayerTimer;
        private Material currentSkin;
        private float abilityCooldown;
        public static int electricAttackDamage;
        private bool isStunned = false;

        //States
        //0- Level 1 - maximum decayed
        //1 - playing dead
        //2 - level 2
        //3 - level 3
        //4 - level 4


        public override void Start()
        {
            base.Start();
            electricAttackDamage = ModContentHandler.Instance.lazarusEnemyAssets.GetConfig<int>("Level 2 & 3 electric attack damage").Value;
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
            maxChargeSpeed = ModContentHandler.Instance.lazarusEnemyAssets.GetConfig<float>("Level 4 Maximum charge speed").Value;
            chargeRampRate = ModContentHandler.Instance.lazarusEnemyAssets.GetConfig<float>("Level 4 Charge ramp rate").Value;
            dashDuration = ModContentHandler.Instance.lazarusEnemyAssets.GetConfig<float>("Level 4 Dash duration").Value;
            electricAttackCooldown = ModContentHandler.Instance.lazarusEnemyAssets.GetConfig<float>("Level 2 and 3 electric attack cooldown").Value;
            grabAttackCooldown = ModContentHandler.Instance.lazarusEnemyAssets.GetConfig<float>("Level 4 dash attack cooldown").Value;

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
            int randomChoice = enemyRandom.Next(0, overallsArray.Length);
            //voice not playing

            overallsRenderer.SetMaterial(overallsArray[randomChoice]);
            agent.speed = lvl1Speed;
            baseEyeColor = eyeMat.GetColor("_EmissiveColor");
            baseSkinEmis= lvl4mat.GetColor("_EmissiveColor");

            openDoorSpeedMultiplier = lvl1doorspeedMult;
            zombieRot.Play();
            currentChargeSpeed = lvl4Speed;
        }

        public override void Update()
        {
            base.Update();
            if (killCooldown > 0f)
            {
                killCooldown -= Time.deltaTime;
            }
            timeSinceLastAttack += Time.deltaTime;
            if (IsOwner)
            {
                abilityCooldown += Time.deltaTime;
                naturalDeathTimer += Time.deltaTime;

                if (currentBehaviourStateIndex == 0 && !inSpecialAnimation && !isStunned)
                {
                    if (naturalDeathTimer >= lvl1NaturalDeathTimer)
                    {
                        killEnemyFakeServerRpc();
                        naturalDeathTimer = 0f;
                    }
                }
                if (currentBehaviourStateIndex == 2 && !inSpecialAnimation && !isStunned)
                {
                    if (naturalDeathTimer >= lvl2NaturalDeathTimer)
                    {
                        killEnemyFakeServerRpc();
                        naturalDeathTimer = 0f;
                    }
                }
                if (currentBehaviourStateIndex == 3 && !inSpecialAnimation && !isStunned)
                {
                    if (naturalDeathTimer >= lvl3NaturalDeathTimer)
                    {
                        killEnemyFakeServerRpc();
                        naturalDeathTimer = 0f;
                    }
                }
                if(currentBehaviourStateIndex==4 && targetPlayer!=null && !inSpecialAnimation && !isCharging && !isChargeRecovering && abilityCooldown>= grabAttackCooldown && !isStunned)
                {
                    seeingPlayerTimer += Time.deltaTime;
                    if (seeingPlayerTimer>4f)
                    {
                        seeingPlayerTimer = 0f;
                        isCharging = true;
                        currentChargeSpeed = lvl4Speed;
                        startChargeServerRpc();
                    }
                }

                if((currentBehaviourStateIndex == 2 || currentBehaviourStateIndex == 3) && targetPlayer != null && !isCastingElectric && !inSpecialAnimation && abilityCooldown >= electricAttackCooldown && !isStunned)
                {
                    seeingPlayerTimer += Time.deltaTime;
                    if (seeingPlayerTimer > 4f)
                    {
                        seeingPlayerTimer = 0f;
                        isCastingElectric = true;
                        startBlastServerRpc();
                    }
                }
                if (isCastingElectric && inSpecialAnimation)
                {
                    agent.speed = 0f;
                }

            }
            if (isCharging)
            {
                currentChargeSpeed = Mathf.MoveTowards(currentChargeSpeed, maxChargeSpeed, chargeRampRate * Time.deltaTime);
                if (base.IsOwner)
                {
                    agent.speed = currentChargeSpeed;
                }

                float t = Mathf.InverseLerp(lvl4Speed, maxChargeSpeed, currentChargeSpeed);
                creatureAnimator.speed = Mathf.Lerp(1f, 2f, t); // ramps from 1 to 2 times speed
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
            if(isResurrecting)
            {
                stunNormalizedTimer = -1f;
            }
            if (stunNormalizedTimer > 0f)
            {
                footsteps.mute = true;
                if (hasStartedKillAnim && IsServer)
                {
                    StopKillAnimationServerRpc(-1);
                }
                if (base.IsOwner)
                {
                    agent.speed = 0f;
                    agent.velocity = Vector3.zero;
                }
                if (isCharging)
                {
                    isCharging = false;
                    creatureAnimator.SetBool("isGrabbing", false);
                    creatureAnimator.speed = 1f;
                    if (chargeCoroutine != null) StopCoroutine(chargeCoroutine);
                }
                Plugin.Logger.LogInfo("Zombie has been stunned");
            }
            else
            {
                footsteps.mute = false;
            }
                isStunned = stunNormalizedTimer >= 0f;

            bool isBashingDoor = false;

            if (cachedDoors != null && currentBehaviourStateIndex != 1)
            {
                float bashRangeSq = 4.5f;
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
                Plugin.Logger.LogInfo("Zombie is bashing door");
                agent.speed = 0f;
            }

            if (currentBehaviourStateIndex != 1 && currentBehaviourStateIndex != 3 && currentBehaviourStateIndex != 4)
            {
                randomGroanTimer += Time.deltaTime;
                if (randomGroanTimer > 5)
                {
                    randomGroanTimer = 0;
                    float random = UnityEngine.Random.Range(1, 10);
                    if (random > 5)
                    {
                        Plugin.Logger.LogDebug($"  Playing random groan SFX");
                        creatureSFX.PlayOneShot(roamingNoises[enemyRandom.Next(0, roamingNoises.Length)]);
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
                    HandlePlayerChase();
                    agent.speed = lvl1Speed;
                    break;
                case 1:
                    agent.speed = 0f;
                    moveTowardsDestination = false;
                    break;
                case 2:
                    agent.speed = lvl2Speed;
                    HandlePlayerChase();
                    break;
                case 3:
                    agent.speed = lvl3Speed;
                    HandlePlayerChase();
                    break;
                case 4:
                    if (!isCharging && !isChargeRecovering)
                    {
                        agent.speed = lvl4Speed;
                    }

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
                if (base.IsOwner && !IsServer)
                {
                    ChangeOwnershipOfEnemy(StartOfRound.Instance.allPlayerScripts[0].actualClientId);
                }
                if (TargetClosestPlayer(bufferDistance: 4f, requireLineOfSight: true))
                {
                    StopSearch(zombSearch);
                    ChangeOwnershipOfEnemy(targetPlayer.actualClientId);
                    SetMovingTowardsTargetPlayer(targetPlayer);
                }
                else if (!zombSearch.inProgress)
                {
                    StartSearch(base.transform.position, zombSearch);
                    //Ownership is not handed back?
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

        [ServerRpc(RequireOwnership = false)]
        private void startBlastServerRpc()
        {
            startBlastClientRpc();
        }
        [ClientRpc]
        private void startBlastClientRpc()
        {
            if (currentBehaviourStateIndex ==3)
            {
                creatureVoice.PlayOneShot(humanPainNoises[enemyRandom.Next(0, humanPainNoises.Length)]);
            }
            if (currentBehaviourStateIndex == 2)
            {
                creatureVoice.PlayOneShot(painNoises[enemyRandom.Next(0, painNoises.Length)]);
            }

            creatureAnimator.SetTrigger("smashFloor");
            isCastingElectric = true;
            if (base.IsOwner)
            {
                inSpecialAnimation = true;
            }
            
            if (shockCoroutine != null) StopCoroutine(shockCoroutine);
            eyeMat.SetColor("_EmissiveColor", baseEyeColor * 30f);
            currentSkin = skinRenderer.GetMaterial();
            currentSkin.SetColor("_EmissiveColor", baseSkinEmis * 8f);
            shockCoroutine = StartCoroutine(shockArea());
        }

        private IEnumerator shockArea()
        {
            yield return new WaitForSeconds(0.5f);
            currentElectricityPrefab = Instantiate(electricityPrefab, transform.position, transform.rotation);
            yield return new WaitForSeconds(1f);
            if (base.IsOwner)
            {
                inSpecialAnimation = false;
                abilityCooldown = 0f;
            }
            isCastingElectric = false;
            yield return new WaitForSeconds(1.5f);
            Destroy(currentElectricityPrefab);
            currentElectricityPrefab = null;
        }

        [ServerRpc(RequireOwnership = false)]
        private void startChargeServerRpc()
        {
            startChargeClientRpc();
        }

        [ClientRpc]
        private void startChargeClientRpc()
        {
            armElectric.Play();
            creatureSFX.PlayOneShot(defibNoise);
            creatureVoice.PlayOneShot(chargeGrunt[enemyRandom.Next(0, chargeGrunt.Length)]);
            creatureAnimator.SetBool("isGrabbing", true);
            isCharging = true;
            hasCollidedDuringCharge = false;
            if (chargeCoroutine != null) StopCoroutine(chargeCoroutine);
            eyeMat.SetColor("_EmissiveColor", baseEyeColor * 30f);
            currentSkin = skinRenderer.GetMaterial();
            currentSkin.SetColor("_EmissiveColor", baseSkinEmis * 8f);
            chargeCoroutine = StartCoroutine(chargeAtPlayer());
        }

        private IEnumerator chargeAtPlayer()
        {
            if(hasCollidedDuringCharge)
            {
                if (base.IsOwner)
                {
                    abilityCooldown = 0f;
                }
                creatureAnimator.SetBool("isGrabbing", false);
                isCharging = false;
                yield break;
            }
            if (base.IsOwner && targetPlayer == null)
            {
                creatureAnimator.SetBool("isGrabbing", false);
                isCharging = false;
                abilityCooldown = 0f;
                yield break;
            }
            if(isStunned)
            {
                creatureAnimator.SetBool("isGrabbing", false);
                isCharging = false;
                yield break;
            }
            float elapsed = 0f;
            while (elapsed < dashDuration)
            {
                if (isStunned)
                {
                    creatureAnimator.SetBool("isGrabbing", false);
                    isCharging = false;
                    creatureAnimator.speed = 1f;
                    eyeMat.SetColor("_EmissiveColor", baseEyeColor);
                    currentSkin.SetColor("_EmissiveColor", baseSkinEmis);
                    if (base.IsOwner)
                    {
                        abilityCooldown = 0f;
                    }
                    yield break;
                }
                elapsed += Time.deltaTime;
                yield return null;
            }
            creatureAnimator.SetBool("isGrabbing", false);
            isCharging = false;
            creatureAnimator.speed = 1f;
            if (base.IsOwner)
            {
                isCharging = false;
                seeingPlayerTimer = 0f;
                agent.speed = 3f;
                isChargeRecovering = true;
                abilityCooldown = 0f;
            }
            if ( hasCollidedDuringCharge)
            {
                isChargeRecovering = false;
                yield break;
            }
            yield return new WaitForSeconds(1.5f);
            isChargeRecovering = false;
            eyeMat.SetColor("_EmissiveColor", baseEyeColor);
            currentSkin.SetColor("_EmissiveColor", baseSkinEmis);
            if (base.IsOwner && !isStunned)
            {
                agent.speed = lvl4Speed;
            }

        }

        [ServerRpc(RequireOwnership=false)]
        private void GrabPlayerByNeckServerRpc(int playerId)
        {
            if (serverIsGrabbing || hasStartedKillAnim || isExecutingKill)
            {
                return;
            }
            PlayerControllerB player = StartOfRound.Instance.allPlayerScripts[playerId];
            if (player == null || player.isPlayerDead)
            {
                return;
            }
           
            serverIsGrabbing = true;
            hasStartedKillAnim = true;
            isExecutingKill = true;
            GrabPlayerClientRpc(playerId);
        }

        [ClientRpc]
        private void GrabPlayerClientRpc (int playerId)
        {
            if (killPlayerCoroutine != null)
            {
                StopCoroutine(killPlayerCoroutine);
            }
            if(chargeCoroutine != null)
            {
                StopCoroutine(chargeCoroutine);
            }
            isChargeRecovering = false;
            isCharging = false;
            seeingPlayerTimer = 0f;
            targetPlayerHolder = StartOfRound.Instance.allPlayerScripts[playerId];
            targetPlayerHolder.inAnimationWithEnemy = this;
            inSpecialAnimation = true;
            hasStartedKillAnim = true;
            isExecutingKill = true;
            //killCooldown = 3f;
            creatureAnimator.SetBool("isGrabbing", false);
            creatureAnimator.SetBool("isExecuting", true);
            killPlayerCoroutine = StartCoroutine(executionRoutine(targetPlayerHolder));
        }

        private IEnumerator executionRoutine(PlayerControllerB targetPlayer)
        {
            if (base.IsOwner)
            {
                agent.speed = 0f;
            }
            targetPlayerHolder.disableLookInput = true;
            Vector3 lookDir = (eye.position - targetPlayer.gameplayCamera.transform.position).normalized;
            targetPlayer.transform.rotation = Quaternion.LookRotation(new Vector3(lookDir.x, 0f, lookDir.z));
            targetPlayer.gameplayCamera.transform.rotation = Quaternion.LookRotation(lookDir);
            targetPlayer.isInElevator = false;
            targetPlayer.isInHangarShipRoom = false;
            creatureSFX.PlayOneShot(strangulation);
            eyeMat.SetColor("_EmissiveColor", baseEyeColor * 30f);
            currentSkin= skinRenderer.GetMaterial();
            currentSkin.SetColor("_EmissiveColor", baseSkinEmis * 8f);
            creatureAnimator.speed = 1f;
            //targetPlayer.JumpToFearLevel(1f);
            float duration = 1.5f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                if(isStunned)
                {
                    yield break;
                }
                if (base.IsOwner)
                {
                    agent.speed = 0f;
                    agent.velocity = Vector3.zero;
                }
                //targetPlayer.JumpToFearLevel(1f);
                if (targetPlayer == null)
                {
                    if (IsServer)
                    {
                        StopKillAnimationServerRpc(-1);
                    }
                    yield break;
                }
                if (targetPlayer.inAnimationWithEnemy != this)
                {
                    if (IsServer)
                    {
                        StopKillAnimationServerRpc(-1);
                    }
                    yield break;
                }
                if (targetPlayer.isPlayerDead)
                {
                    if (IsServer)
                    {
                        StopKillAnimationServerRpc(-1);
                    }
                    yield break;
                }
                if (!hasStartedKillAnim || !isExecutingKill || isEnemyDead)
                {
                    yield break;
                }
                Vector3 targetPos = grabPos.position;
                targetPlayer.transform.position = targetPos;
                elapsed += Time.deltaTime;
                yield return null;
            }
            timeSinceLastAttack = 0f;
            if (IsServer)
            {

                KillFinishedServerRpc((int)targetPlayer.playerClientId);
            }
        }

        [ServerRpc(RequireOwnership = false)]
        public void KillFinishedServerRpc(int playerId)
        {
            if (!hasStartedKillAnim && !isExecutingKill)
            {
                return;
            }
            KillFinishedClientRpc(playerId);
        }

        [ClientRpc]
        public void KillFinishedClientRpc(int playerId)
        {
            targetPlayerHolder.disableLookInput = false;
            creatureSFX.Stop();
            eyeMat.SetColor("_EmissiveColor", baseEyeColor);
            currentSkin.SetColor("_EmissiveColor", baseSkinEmis);
            if (playerId >= 0 && playerId < StartOfRound.Instance.allPlayerScripts.Length)
            {
                PlayerControllerB victim = StartOfRound.Instance.allPlayerScripts[playerId];
                if (victim != null && victim == GameNetworkManager.Instance.localPlayerController && !victim.isPlayerDead)
                {
                    victim.DamagePlayer(100, hasDamageSFX: true, callRPC: true, CauseOfDeath.Strangulation, 1);
                }
            }
            if (killPlayerCoroutine != null)
            {
                StopCoroutine(killPlayerCoroutine);
            }
            hasStartedKillAnim = false;
            inSpecialAnimation = false;
            serverIsGrabbing = false;
            isExecutingKill = false;
            Debug.Log("EAR: Kill finished.");
            if (targetPlayerHolder != null)
            {
                targetPlayerHolder.inAnimationWithEnemy = null;
                targetPlayerHolder = null;
            }
            creatureAnimator.SetBool("isExecuting", false);
            Debug.Log($"!!Lazarus Client!!: Finished kill called. IsOwner={base.IsOwner}");
            if (base.IsOwner && !IsServer)
            {
                ChangeOwnershipOfEnemy(0);
            }
        }

        [ServerRpc(RequireOwnership = false)]
        public void StopKillAnimationServerRpc(int hitterId)
        {
            StopKillAnimationClientRpc(hitterId);
        }

        [ClientRpc]
        public void StopKillAnimationClientRpc(int hitterId)
        {
            targetPlayerHolder.disableLookInput = false;
            eyeMat.SetColor("_EmissiveColor", baseEyeColor);
            currentSkin.SetColor("_EmissiveColor", baseSkinEmis);
            if (killPlayerCoroutine != null)
            {
                StopCoroutine(killPlayerCoroutine);
            }
            if (targetPlayerHolder != null)
            {
                targetPlayerHolder.inAnimationWithEnemy = null;
                targetPlayerHolder = null;
            }
            inSpecialAnimation = false;
            hasStartedKillAnim = false;
            serverIsGrabbing = false;
            isExecutingKill = false;
            killCooldown = 3f;
            creatureAnimator.SetBool("isExecuting", false);

            if (hitterId != -1)
            {
                PlayerControllerB hitter = StartOfRound.Instance.allPlayerScripts[hitterId];
                if (hitter != null && IsServer)
                {
                    targetPlayer = hitter;
                }
            }
            Debug.Log($"!!EAR Client!!t: Stop kiill anim called. IsOwner={base.IsOwner}");
            if (base.IsOwner && !IsServer)
            {
                ChangeOwnershipOfEnemy(0);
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
                fakeDeathSequenceClientRpc(deathTime, deathAnim, previousState);
            }
        }

        [ClientRpc]
        private void fakeDeathSequenceClientRpc(float deathTime, string deathAnim, int prevState)
        {
            this.previousState = prevState;
            StartCoroutine(playDead(deathTime, deathAnim));
            breathingAudio.Stop();
        }

        private IEnumerator playDead(float deathTime, string deathAnim)
        {
            isResurrecting = true;
            targetPlayer = null;
            movingTowardsTargetPlayer = false;
            creatureAnimator.SetBool(deathAnim, true);
            if (previousState == 0 || previousState == 2)
            {
                creatureSFX.PlayOneShot(deathNoises[enemyRandom.Next(0, deathNoises.Length)]);
            }
            if (previousState == 3)
            {
                creatureSFX.PlayOneShot(humanPainNoises[enemyRandom.Next(0, humanPainNoises.Length)]);
            }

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
                FinishResurrectClientRpc(currentBehaviourStateIndex);
            }

        }

        [ClientRpc]
        private void FinishResurrectClientRpc(int newState)
        {
            if (newState == 2)
            {
                creatureAnimator.SetTrigger("lvl2Walk");
                breathingAudio.Play();
                openDoorSpeedMultiplier = lvl2doorspeedMult;
                deathTime = lvl2PlayDeadDuration;
                agent.speed = lvl2Speed;
                lvlDamageCurrent = lvl2Damage;
                enemyHP = lvl2HP;
                Plugin.Logger.LogInfo($"Health is: {enemyHP}, Speed is {agent.speed}, death time is: {deathTime}.");
            }
            if (newState == 3)
            {
                creatureAnimator.SetTrigger("lvl3Walk");
                breathingAudio.clip = humanbreathing;
                openDoorSpeedMultiplier = lvl3doorspeedMult;
                deathTime = lvl3PlayDeadDuration;
                agent.speed = lvl3Speed;
                enemyHP = lvl3HP;
                lvlDamageCurrent = lvl3Damage;
                breathingAudio.Play();
                zombieRot.Stop();
                Plugin.Logger.LogInfo($"Health is: {enemyHP}, Speed is {agent.speed}, death time is: {deathTime}.");
            }
            if (newState == 4)
            {

                creatureAnimator.SetTrigger("lvl4Walk");
                breathingAudio.Play();
                zombieRot.Stop();
                openDoorSpeedMultiplier = lvl4doorspeedMult;
                agent.speed = lvl4Speed;
                lvlDamageCurrent = lvl4Damage;
                enemyType.canDie = false;
                Plugin.Logger.LogInfo($"CanDie: {this.enemyType.canDie}, Speed is {agent.speed}, death time is: {deathTime}.");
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

            }
            else if (previousState == 2)
            {
                SwitchToBehaviourState(3);
            }
            else if (previousState == 3)
            {
                SwitchToBehaviourState(4);

            }
        }

        public override void OnDestroy()
        {
            base.OnDestroy();
            if (currentElectricityPrefab!=null)
            {
                Destroy(currentElectricityPrefab);
            }
        }

        public override void OnCollideWithPlayer(Collider other)
        {
            if (isEnemyDead || isStunned)
            {
                return;
            }
            if (!other.gameObject.GetComponent<PlayerControllerB>())
            {
                return;
            }
            if (currentBehaviourStateIndex == 1 || isCastingElectric) return;
            Plugin.Logger.LogDebug("  Zombie collided with player: " + other.gameObject.name);
            base.OnCollideWithPlayer(other);
            if(isCharging)
            {
                PlayerControllerB playerControllerB = MeetsStandardPlayerCollisionConditions(other);
                if (playerControllerB!=null && !inSpecialAnimation)
                {
                    hasCollidedDuringCharge = true;

                    GrabPlayerByNeckServerRpc((int)playerControllerB.playerClientId);
                }
            }
            if (!(timeSinceLastAttack < 2f) && !isCharging && !inSpecialAnimation)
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
            if (isExecutingKill)
            {
                StopKillAnimationServerRpc(playerWhoHit != null ? (int)playerWhoHit.playerClientId : -1);
            }
            if (isEnemyDead || currentBehaviourStateIndex == 1) return;
            if (currentBehaviourStateIndex == 4)
            {
                TakeDamageClientRpc();
            }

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
            if(!isCastingElectric)
            {
                creatureAnimator.SetTrigger("hurt");
            }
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
            Plugin.Logger.LogDebug($"Zombie has been hurt :(");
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
                float cutoff = Mathf.Lerp(0.01f, 0.5f, progress);

                fromSkinMat.SetFloat("_AlphaCutoff", cutoff);
                eyeMat.SetFloat("_AlphaCutoff", cutoff);

                yield return null;
            }
            fromSkinMat.SetFloat("_AlphaCutoff", 0.5f);
            eyeMat.SetFloat("_AlphaCutoff", 0.5f);

            Material toSkinMat = new Material(targetMaterial);
            toSkinMat.SetFloat("_AlphaCutoff", 0.5f);
            skinRenderer.material = toSkinMat;

            elapsed = 0f;
            while (elapsed < dissolveDuration)
            {
                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / dissolveDuration);
                float cutoff = Mathf.Lerp(0.5f, 0.01f, progress);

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
