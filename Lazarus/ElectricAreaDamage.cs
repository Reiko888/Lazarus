using GameNetcodeStuff;
using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace Lazarus
{
    public class ElectricAreaDamage : NetworkBehaviour
    {
        public BoxCollider damageDetectCollider;
        public AudioSource electricAudio;
        private float damageIFrame;

        private void Start()
        {
            electricAudio.Play();
        }

        private void Update()
        {
            damageIFrame += Time.deltaTime;

        }


        private void OnTriggerStay(Collider other)
        {
            if (damageIFrame <= 0.25f) return;

            PlayerControllerB player = other.GetComponent<PlayerControllerB>();
            if (player != null && player == GameNetworkManager.Instance.localPlayerController && !player.isPlayerDead)
            {
                damageIFrame = 0f;
                player.DamagePlayer(LazarusAI.electricAttackDamage, true, true, CauseOfDeath.Electrocution, 3);
                Plugin.Logger.LogDebug($"Player damaged {player.playerUsername}");
            }
        }
    }
}
