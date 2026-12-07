using UnityEngine;

public class FireTrailFollow : MonoBehaviour
{
    private Transform meteor;
    private float offsetY;

    private void Awake()
    {
        meteor = transform.parent;

        offsetY = transform.localPosition.y;

        transform.SetParent(null);
    }

    private void LateUpdate()
    {
        if (meteor == null)
        {
            Destroy(gameObject);
            return;
        }

        transform.position =
            meteor.position + Vector3.up * offsetY;

        transform.rotation = Quaternion.identity;
    }
}