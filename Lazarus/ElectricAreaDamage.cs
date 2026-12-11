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
        public List<PlayerControllerB> playersInCollider = new List<PlayerControllerB>();
        private float damageIFrame;

        private void Start()
        {
            electricAudio.Play();
        }

        private void Update()
        {
            damageIFrame += Time.deltaTime;
            playersInCollider.Clear();
            foreach (PlayerControllerB p in StartOfRound.Instance.allPlayerScripts)
            {
                if (p != null && !p.isPlayerDead && p.isPlayerControlled && p.playerCollider != null)
                {
                    if (damageDetectCollider.bounds.Intersects(p.playerCollider.bounds))
                    {
                        playersInCollider.Add(p);
                        
                    }

                }
            }

            foreach (PlayerControllerB p in playersInCollider)
            {
                if (p != null && !p.isPlayerDead && p.isPlayerControlled && p.playerCollider != null && damageIFrame>0.25f)
                {
                    damageIFrame = 0f;
                    p.DamagePlayer(LazarusAI.electricAttackDamage, true, true, CauseOfDeath.Electrocution);
                    Plugin.Logger.LogInfo($"Sending zaps to {p}");
                }
            }


        }

    }
}
