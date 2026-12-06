using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerBehavior : MonoBehaviour
{

    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float rotationSpeed = 10f;
    
    public Transform characterModel;
    private CharacterController controller;
    private float groundY;
    private Quaternion initialModelRotation;
    private float currentY = 0f;

    // Start is called before the first frame update
    void Start()
    {
        controller = GetComponent<CharacterController>();  
        groundY = transform.position.y; // locks y of init position

        if (characterModel != null)
        {
            initialModelRotation = characterModel.rotation;
        }
    }

    // Update is called once per frame
    void Update()
    {
        Vector3 direction = Vector3.zero;

        if (Input.GetKey(KeyCode.W))
            direction += Vector3.forward;

        if (Input.GetKey(KeyCode.S))
            direction += Vector3.back;

        if (Input.GetKey(KeyCode.A))
            direction += Vector3.left;

        if (Input.GetKey(KeyCode.D))
            direction += Vector3.right;

        direction = Vector3.ClampMagnitude(direction, 1f);

        // Move player
        controller.Move(direction * moveSpeed * Time.deltaTime);

        //hard lock y level
        if(!Mathf.Approximately(transform.position.y, groundY))
        {
            controller.enabled = false;
            Vector3 pos = transform.position;
            pos.y = groundY;
            transform.position = pos;
            controller.enabled = true;
        }

        // Rotate only the visual model
        if (direction.sqrMagnitude > 0.01f && characterModel != null)
        {
            float targetY = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;

            currentY = Mathf.LerpAngle(currentY, targetY, rotationSpeed * Time.deltaTime);

            characterModel.rotation = Quaternion.AngleAxis(currentY, Vector3.up) * initialModelRotation;
        }
    }
}
