using MazeGame.Core;
using UnityEngine;

namespace MazeGame.Level
{
    /// <summary>
    /// A collectable key. Spins in place; collected when the Player walks into it.
    /// Setup: add a Collider (set to "Is Trigger") and this script. Make it a prefab.
    ///
    /// Owner: Esther. Grace can swap the mesh and add a glow; Shi Chee's AudioManager
    /// plays the pickup sound automatically through GameEvents.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class KeyItem : MonoBehaviour
    {
        [SerializeField] private float spinSpeed = 90f;
        [SerializeField] private float bobHeight = 0.15f;
        [SerializeField] private float bobSpeed = 2f;
        [Tooltip("Optional particle effect spawned on pickup.")]
        [SerializeField] private GameObject pickupVfxPrefab;

        private Vector3 startPosition;

        private void Reset()
        {
            GetComponent<Collider>().isTrigger = true;
        }

        private void Start()
        {
            startPosition = transform.position;
        }

        private void Update()
        {
            transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
            transform.position = startPosition + Vector3.up * (Mathf.Sin(Time.time * bobSpeed) * bobHeight);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Player")) return;

            if (GameManager.Instance != null) GameManager.Instance.CollectKey();
            if (pickupVfxPrefab != null) Instantiate(pickupVfxPrefab, transform.position, Quaternion.identity);

            Destroy(gameObject);
        }
    }
}
