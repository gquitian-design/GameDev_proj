using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerBehavior : MonoBehaviour
{

    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float rotationSpeed = 10f;
    
    public Transform characterModel;
    [SerializeField] private Animator animator;
    private CharacterController controller;
    private float groundY;
    // Start is called before the first frame update
    void Start()
    {
      controller = GetComponent<CharacterController>();  
      groundY = transform.position.y; // locks y of init position
      if (animator == null) animator = GetComponentInChildren<Animator>();
      if (animator != null) animator.applyRootMotion = false;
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

        bool isMoving = direction.sqrMagnitude > 0.01f;
        if (animator != null)
        {
            animator.SetFloat("Speed", isMoving ? 1f : 0f);
        }

        // Rotate only the visual model
        if (isMoving && characterModel != null)
        {
            float targetY = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;

            float newY = Mathf.LerpAngle(characterModel.eulerAngles.y, targetY, rotationSpeed * Time.deltaTime);

        // Rotate only around Y so the player stays upright
            characterModel.rotation = Quaternion.Euler(0f, newY, 0f);
        }
    }
}
