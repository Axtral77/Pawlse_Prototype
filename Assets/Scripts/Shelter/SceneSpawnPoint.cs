using UnityEngine;

/// <summary>
/// Marks a named entrance/exit spawn point in a scene so SceneTransitionManager
/// can place and orient the Player accurately after fading into the scene.
/// </summary>
public class SceneSpawnPoint : MonoBehaviour
{
    [Header("Spawn Identity")]
    [SerializeField] private string spawnId = "Default";
    [Tooltip("True = Player faces right (flipX = false); False = Player faces left (flipX = true).")]
    [SerializeField] private bool faceRight = true;

    public string SpawnId => spawnId;
    public bool FaceRight => faceRight;

    public void Configure(string id, bool shouldFaceRight)
    {
        spawnId = id;
        faceRight = shouldFaceRight;
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.3f, 0.95f, 0.55f, 0.85f);
        Gizmos.DrawWireSphere(transform.position, 0.4f);
        Vector3 dir = faceRight ? Vector3.right : Vector3.left;
        Gizmos.DrawLine(transform.position, transform.position + dir * 0.9f);
    }
}
