using UnityEngine;

public class MenuBackdropCamera : MonoBehaviour
{
    [SerializeField] private Vector3 focusPoint = new Vector3(0f, 1.2f, 0f);
    [SerializeField] private float orbitDegreesPerSecond = 5f;

    private void Update()
    {
        transform.RotateAround(focusPoint, Vector3.up, orbitDegreesPerSecond * Time.deltaTime);
        transform.LookAt(focusPoint);
    }
}
