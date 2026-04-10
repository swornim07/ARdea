using UnityEngine;

public class PersistentCamera : MonoBehaviour
{
    void Awake()
    {
        if (FindObjectsOfType<Camera>().Length > 1)
        {
            Destroy(gameObject);
            return;
        }

        DontDestroyOnLoad(gameObject);
    }
}