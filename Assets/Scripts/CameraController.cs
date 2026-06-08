using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CameraController : MonoBehaviour
{
    public Transform player;
    private Rigidbody playerRB;
    public Vector3 Offset;
    public float speed;
    private bool isLookingBack = true;
    private float OriginalXPosition;
    

    void Start()
    {
        playerRB = player.GetComponent<Rigidbody>();
        OriginalXPosition = Offset.x;
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.B))
        {
            isLookingBack = !isLookingBack;
            Offset.x = OriginalXPosition * -1f;
        }
    }

    void FixedUpdate()
    {
        Vector3 playerForward = player.transform.forward;
        Vector3 cameraPosition = player.position + playerForward * (isLookingBack ? -5f : 5f) + Offset;
        transform.position = Vector3.Lerp(transform.position, cameraPosition, speed * Time.deltaTime);
        transform.LookAt(player);
    }

    public bool IsMovingBackwards() => Vector3.Dot(playerRB.linearVelocity, player.transform.forward) < 0;
}
