using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.ProBuilder;
using static UnityEngine.ProBuilder.AutoUnwrapSettings;

public class PlayerController : MonoBehaviour
{
    [SerializeField] private bool enableAirStrafing = true;

    [SerializeField] private float walkSpeed = 12f;
    [SerializeField] private float runSpeed = 16f;
    [SerializeField] private float wishCap = 4f;

    [SerializeField] private float jumpForce = 7f;
    [SerializeField] private float gravity = 12f;
    [SerializeField] private float initialFallVelocity = -2f;

    [SerializeField] private float groundAccel = 5f;
    [SerializeField] private float maxGroundSpeed = 5f;
    [SerializeField] private float groundFriction = 2f;

    [SerializeField] private float airAccel = 10f;
    [SerializeField] private float maxAirSpeed = 5f;
    [SerializeField] private float airFriction = 2f;

    [SerializeField] private float impulseDecayAir = 5f;
    [SerializeField] private float impulseDecay = 5f;

    [SerializeField] private Transform camTransform;
    [SerializeField] private CharacterController characterController;
    [SerializeField] private Collider collider;

    [SerializeField] private InputActionReference moveAction;
    [SerializeField] private InputActionReference jumpAction;
    [SerializeField] private InputActionReference sprintAction;

    [SerializeField] private TextMeshProUGUI textMeshProUGUI;

    public Vector2 moveInput;
    public Vector3 currentVelocity;
    private Vector3 secondVelocity;
    private Vector3 addVelocity;
    private Vector3 finalMove;
    //public Vector3 impulseVelocity;

    private float speed;
    private bool isGrounded;
    private float verticalVelocity;

    private float skinWidth = 0.015f;

    void OnEnable()
    {
        moveAction.action.performed += StoreMovementInput;
        moveAction.action.canceled += StoreMovementInput;

        jumpAction.action.performed += JumpInput;

        sprintAction.action.performed += SprintInput;
        sprintAction.action.canceled += SprintInput;


    }
    void OnDisable()
    {
        moveAction.action.performed -= StoreMovementInput;
        moveAction.action.canceled -= StoreMovementInput;

        jumpAction.action.performed -= JumpInput;

        sprintAction.action.performed -= SprintInput;
        sprintAction.action.canceled -= SprintInput;

    }

    void Awake()
    {
        skinWidth = characterController.skinWidth;
        //collider.bounds.Expand(-2 * skinWidth);
    }



    void Update()
    {
        isGrounded = characterController.isGrounded;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false; 

        HandleGravity();
        HandleMovement();

        //textMeshProUGUI.text = Mathf.RoundToInt(characterController.velocity.magnitude).ToString();
        textMeshProUGUI.text = ($"{Mathf.RoundToInt(verticalVelocity)}, {Mathf.RoundToInt(new Vector3(characterController.velocity.x, 0f, characterController.velocity.z).magnitude)}");
    }





    void StoreMovementInput(InputAction.CallbackContext context)
    {
        //Raw move input
        moveInput = context.ReadValue<Vector2>();
    }

    void JumpInput(InputAction.CallbackContext context)
    {
        //Jump check
        if (isGrounded)
        {
            verticalVelocity = jumpForce;
        }
    }

    void SprintInput(InputAction.CallbackContext context)
    {
        //Allow sprinting
        //Debug.Log(context.phase);
    }





    void HandleGravity()
    {
        //Constantly pull the player continously when falling without jumping
        if (isGrounded && verticalVelocity < 0)
        {
            verticalVelocity = initialFallVelocity;
            //impulseVelocity.y = 0f;
        }

        //when not grounded, (Jumping) pull the player down
        verticalVelocity -= gravity * 1.05f * Time.deltaTime;
    }

    void HandleMovement()
    {
        //Set Speed
        speed = walkSpeed;
        //Get direction Vector/Arrow, Clamp it under 1 to prevent faster strafing, and then apply speed
        Vector3 directionUnclamped = Quaternion.Euler(0f, camTransform.eulerAngles.y, 0f) * new Vector3(moveInput.x, 0, moveInput.y);
        //Vector3 directionUnclamped = camTransform.TransformDirection(new Vector3(moveInput.x, 0, moveInput.y));
        Vector3 direction = directionUnclamped.normalized; // makes it 1

        //instead of slowly moving towards targetvelocity automatically, you add speed instead until you reach that.
        if (isGrounded)
        {
            currentVelocity = GroundAccelerate(direction, currentVelocity);
            secondVelocity = GroundAccelerate(direction, secondVelocity);
        }
        else
        {
            currentVelocity = AirAccelerate(direction, currentVelocity);
            secondVelocity = AirAccelerate(direction, secondVelocity);
        }

        //addVelocity = currentVelocity - secondVelocity;

        

        Vector3 normalVelocity = secondVelocity;
        Vector3 residualVelocity = currentVelocity - secondVelocity;

        Debug.DrawRay(transform.position, currentVelocity, Color.pink);
        Debug.DrawRay(transform.position, normalVelocity, Color.orange);
        //Debug.DrawRay(transform.position, finalMove, Color.blue);
        Debug.DrawRay(transform.position, residualVelocity, Color.purple);
        //Debug.DrawRay(transform.position, transform.forward * 10f, Color.yellow);

        Vector3 frameMove = normalVelocity * Time.deltaTime;

        float distance = frameMove.magnitude + skinWidth;
        RaycastHit hit;

        //cast to the direction moving
        if(Physics.SphereCast(transform.position, collider.bounds.extents.x, normalVelocity.normalized, out hit, distance))
        {
            Vector3 leftoverVelocity = normalVelocity.normalized * (hit.distance - skinWidth); //distance to wall in velocity
            Vector3 cutVelocity = normalVelocity - leftoverVelocity;
            Vector3 projectedVelocity = Vector3.ProjectOnPlane(cutVelocity, hit.normal);

            //Debug.Log($"fm: {frameMove}, lv: {leftoverVelocity}, cv: {cutVelocity}, pj: {projectedVelocity}, Cv: {currentVelocity}");
            //Debug.Log("hit");
            //Debug.Log(hit.collider);

            normalVelocity = (leftoverVelocity + projectedVelocity);

            //currentVelocity.y = 0f
            residualVelocity = Vector3.Reflect(addVelocity, hit.normal);
            if(residualVelocity != Vector3.zero)
            {
                normalVelocity = Vector3.Reflect(normalVelocity, hit.normal);
            }
            //currentVelocity += addVelocity;
        }

        secondVelocity = normalVelocity;
        currentVelocity = normalVelocity + residualVelocity;
        addVelocity = residualVelocity;

        //Debug.Log($"{currentVelocity}, {addVelocity}, {finalMove}");
        //Final movement to apply
        //finalMove = currentVelocity + impulseVelocity;
        //finalMove.y = verticalVelocity + impulseVelocity.y;

        Debug.Log($"{currentVelocity}, {secondVelocity}, {addVelocity}");

        finalMove = currentVelocity;
        finalMove.y = verticalVelocity;

        //if (!isGrounded) addVelocity = Vector3.MoveTowards(addVelocity, Vector3.zero, 5f);
        //if (isGrounded) addVelocity = Vector3.MoveTowards(addVelocity, Vector3.zero, 5f);

        //if (!isGrounded) speed = Mathf.Lerp(speed, 16f, 1f - Mathf.Exp(-impulseDecayAir * Time.deltaTime));
        //if (isGrounded) speed = Mathf.Lerp(speed, 16f, 1f - Mathf.Exp(-impulseDecay * Time.deltaTime));

        characterController.Move((finalMove) * Time.deltaTime);

        }

        Vector3 AirAccelerate(Vector3 direction, Vector3 currentVelocity)
        {
            float wishSpeed = direction.magnitude * speed;
            maxAirSpeed = wishSpeed;
            if (wishSpeed > 2f) wishSpeed = 2f;

            float currentSpeed = Vector3.Dot(currentVelocity, direction); //direction = wishV
            float addSpeed = wishSpeed - currentSpeed; //returns how much speed is left allowed, also wont add if result is negative
            if (addSpeed > 0f) //if there is still room to add speed
            {
                float accel = maxAirSpeed * airAccel * Time.deltaTime;
                if (accel > addSpeed) accel = addSpeed;
                accel = Mathf.Min(addSpeed, accel); //apply the smaller change if any
                currentVelocity += direction * accel; //add to velocity
        }

            return currentVelocity;
            //Debug.Log($"CurrentVelocity: {currentSpeed}, {currentVelocity}, {finalMove}");
        }

        Vector3 GroundAccelerate(Vector3 direction, Vector3 currentVelocity)
        {

            float wishSpeed = direction.magnitude * speed;
            maxGroundSpeed = wishSpeed;
            if (wishSpeed > 2f) wishSpeed = 2f;

            float currentSpeed = Vector3.Dot(currentVelocity, direction); //direction = wishV
            float addSpeed = maxGroundSpeed - currentSpeed; //returns how much speed is left allowed, also wont add if result is negative
            if (addSpeed > 0f) //if there is still room to add speed
            {
                float accel = maxGroundSpeed * groundAccel * Time.deltaTime;
                if (accel > addSpeed) accel = addSpeed;
                accel = Mathf.Min(addSpeed, accel); //apply the smaller change if any
                currentVelocity += direction * accel; //add to velocity
            }


            Vector3 friction = currentVelocity * groundFriction * Time.deltaTime;
            currentVelocity -= friction;

            return currentVelocity;

            //Debug.Log($"CurrentVelocity: {currentSpeed}, {currentVelocity}, {finalMove}");
        }

    /*public Vector3 AddImpulse(Vector3 direction, float force)
    {
        //Debug.Log("AddImpulse");

        Vector3 impulseAmount = direction * force;

        return impulseAmount;
    }*/
    public void AddImpulse2(Vector3 direction, float force)
    {
        //Debug.Log("AddImpulse");
        

        addVelocity = direction * force;
        //Debug.Log(addVelocity);
        currentVelocity += new Vector3(addVelocity.x, 0f, addVelocity.z);
        if (!isGrounded) verticalVelocity += addVelocity.y;
    }

    //need to start a coroutine that adds addvelocity every frame and decreses it once it spikes
}
