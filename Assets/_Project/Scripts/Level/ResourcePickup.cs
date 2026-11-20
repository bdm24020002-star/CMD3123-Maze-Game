using MazeGame.Player;
using UnityEngine;

namespace MazeGame.Level
{
    /// <summary>
    /// A pickup that refills the player's ResourceMeter (battery, oxygen tank, etc.).
    /// Setup: a Collider (Is Trigger) and this script. Make it a prefab.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class ResourcePickup : MonoBehaviour
    {
        [SerializeField] private float refillAmount = 30f;
        [SerializeField] private AudioClip pickupSound;

        private void Reset()
        {
            GetComponent<Collider>().isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Player")) return;

            var meter = other.GetComponentInParent<ResourceMeter>();
            if (meter == null) return;

            meter.Refill(refillAmount);
            if (pickupSound != null) AudioSource.PlayClipAtPoint(pickupSound, transform.position);
            Destroy(gameObject);
        }
    }
}
