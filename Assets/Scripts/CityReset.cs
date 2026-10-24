using UnityEngine;
using UnityEngine.InputSystem;

public class CityReset : MonoBehaviour
{
    public PlayerCarController playerCar;
    public Transform spawnPoint;
    public ChaseCamera followCamera;

    void Update()
    {
        if (playerCar == null || spawnPoint == null) return;

        bool resetPressed = Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame;
        if (resetPressed || playerCar.transform.position.y < -5f)
        {
            ResetCar();
        }
    }

    public void ResetCar()
    {
        if (playerCar == null || spawnPoint == null) return;

        playerCar.ResetToPose(spawnPoint.position, spawnPoint.rotation);
        Physics.SyncTransforms();
        if (followCamera != null) followCamera.SnapToTarget();
    }
}
