using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    public Transform cam;
    public float walkSpeed = 3.5f, runSpeed = 7f, strideSpeed = 2.2f, jumpHeight = 1.1f, gravity = -20f;

    CharacterController body;
    Vector3 spawn;
    float vy;

    public bool Grounded => body.isGrounded;
    public Vector3 Dash { get; set; }

    Animator anim;

    void Awake()
    {
        body = GetComponent<CharacterController>();
        spawn = transform.position;
        anim = GetComponentInChildren<Animator>();
    }

    void Update()
    {
        var k = Keyboard.current;
        var g = Gamepad.current;
        var input = Vector2.zero;
        bool run = false, jump = false;
        bool blocked = Game.I && Game.I.hud.Blocking;
        if (k != null && !blocked)
        {
            if (k.wKey.isPressed) input.y += 1;
            if (k.sKey.isPressed) input.y -= 1;
            if (k.dKey.isPressed) input.x += 1;
            if (k.aKey.isPressed) input.x -= 1;
            run = k.leftShiftKey.isPressed;
            jump = k.spaceKey.wasPressedThisFrame;
        }
        if (g != null && !blocked)
        {
            input += g.leftStick.ReadValue();
            run |= g.leftStickButton.isPressed;
            jump |= g.buttonSouth.wasPressedThisFrame;
        }
        input = Vector2.ClampMagnitude(input, 1f);

        var yaw = Quaternion.Euler(0, cam ? cam.eulerAngles.y : 0, 0);
        var move = yaw * new Vector3(input.x, 0, input.y);
        if (move.sqrMagnitude > 0.01f)
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(move), 15f * Time.deltaTime);

        if (body.isGrounded && vy < 0) vy = -4f;
        if (body.isGrounded && jump) vy = Mathf.Sqrt(-2f * gravity * jumpHeight);
        vy += gravity * (vy < 0 ? 1.4f : 1) * Time.deltaTime; // cai mais rápido do que sobe: o pulo não flutua

        float gear = Game.I ? Game.I.Bonus(i => i.speed) : 0; // runa ou anel
        body.Move((move * ((run ? runSpeed : walkSpeed) + gear) + Dash + Vector3.up * vy) * Time.deltaTime);

        if (anim)
        {
            var v = move == Vector3.zero && Dash == Vector3.zero ? Vector3.zero : body.velocity; // empurrado por inimigo não é andar
            v.y = 0;
            anim.SetFloat("Speed", v.magnitude, 0.1f, Time.deltaTime);
            anim.SetFloat("Rate", Mathf.Clamp(v.magnitude / strideSpeed, 0.8f, 2.2f));
            anim.SetBool("Grounded", body.isGrounded);
        }

        // rede de segurança: nunca deixar o jogador fora do mapa
        var p = transform.position;
        if (p.y < -5f || Mathf.Abs(p.x) > 450f || Mathf.Abs(p.z) > 450f) Teleport(spawn);
    }

    public void Teleport(Vector3 position)
    {
        body.enabled = false;
        transform.position = position;
        body.enabled = true;
        vy = 0;
    }
}
