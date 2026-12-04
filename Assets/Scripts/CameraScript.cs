
using UnityEngine;

public class CinematicCamera : MonoBehaviour
{
    [System.Serializable]
    public class CameraShot
    {
        public string shotName;
        public Transform cameraPosition;
        public Transform lookAtTarget;
        public float duration = 7f;
    }

    [Header("Camera Shots")]
    public CameraShot[] shots;

    [Header("Settings")]
    public bool playOnStart = true;
    public bool loop = false;
    public bool useSmoothMovement = true;

    [Header("Optional")]
    public float startDelay = 1f;

    private int currentShot;
    private float shotTimer;
    private bool playing;

    private Vector3 startPosition;
    private Quaternion startRotation;

    void Start()
    {
        if (playOnStart)
            Invoke(nameof(PlayTour), startDelay);
    }

    public void PlayTour()
    {
        if (shots == null || shots.Length == 0)
        {
            Debug.LogWarning("No camera shots assigned!");
            return;
        }

        currentShot = 0;
        playing = true;
        BeginShot();
    }

    void BeginShot()
    {
        if (!IsValidShot(currentShot))
        {
            playing = false;
            Debug.LogWarning("Camera shot is missing a target.");
            return;
        }

        shotTimer = 0f;
        startPosition = transform.position;
        startRotation = transform.rotation;
    }

    bool IsValidShot(int index)
    {
        return shots[index] != null &&
               shots[index].cameraPosition != null &&
               shots[index].lookAtTarget != null;
    }

    void Update()
    {
        if (!playing)
            return;

        CameraShot shot = shots[currentShot];

        shotTimer += Time.deltaTime;

        float t = Mathf.Clamp01(
            shotTimer / Mathf.Max(0.01f, shot.duration)
        );

        if (useSmoothMovement)
            t = t * t * (3f - 2f * t);

        Vector3 targetPosition =
            shot.cameraPosition.position;

        Quaternion targetRotation =
            Quaternion.LookRotation(
                shot.lookAtTarget.position - targetPosition
            );

        transform.position = Vector3.Lerp(
            startPosition,
            targetPosition,
            t
        );

        transform.rotation = Quaternion.Slerp(
            startRotation,
            targetRotation,
            t
        );

        if (shotTimer >= shot.duration)
        {
            currentShot++;

            if (currentShot >= shots.Length)
            {
                if (loop)
                    currentShot = 0;
                else
                {
                    playing = false;
                    Debug.Log("Cinematic tour complete!");
                    return;
                }
            }

            BeginShot();
        }
    }
}
