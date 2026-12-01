using UnityEngine;

namespace LeagueTry
{
    [RequireComponent(typeof(Rigidbody))]
    public class RugbyDefender : MonoBehaviour
    {
        public RoundManager rounds;
        public float safeJumpHeight = 0.45f;

        public float minimumX = -10f;
        public float maximumX = 10f;

        public float startingSpeed = 2f;
        public float speedPerRound = 0.3f;
        public float maximumSpeed = 5f;

        [Min(0f)] public float detectionDistance = 18f;
        [Min(0f)] public float turnSpeed = 120f;
        [Min(0f)] public float resetDelay = 0.8f;

        [Range(0.1f, 0.95f)]
        public float playerSpeedLimit = 0.85f;

        private Rigidbody body;
        private Vector3 movementDirection;
        private float readyTime;

        private void Awake()
        {
            body = GetComponent<Rigidbody>();

            // The script controls movement without gravity.// El script controla el movimiento sin gravedad.

            body.useGravity = false;
            body.isKinematic = true;
        }

        private void OnEnable()
        {
            // Give the player time to react when defenders return.// Damos tiempo al jugador para reaccionar cuando regresan los defensores.

            movementDirection = Vector3.zero;
            readyTime = Time.time + resetDelay;
        }

        private bool CanAct()
        {
            return rounds != null &&
                rounds.isActiveAndEnabled &&
                !rounds.isGameOver &&
                !rounds.isConversionActive &&
                rounds.player != null &&
                rounds.player.isActiveAndEnabled &&
                Time.time >= readyTime;
        }

        private void FixedUpdate()
        {
            if (!CanAct())
            {
                return;
            }

            // Follow the player on the ground without following jump height.// Seguimos al jugador por el suelo sin seguir la altura del salto.

            Vector3 toPlayer =
                rounds.player.transform.position - body.position;

            toPlayer.y = 0f;

            float distance = toPlayer.magnitude;

            if (distance > detectionDistance || distance < 0.01f)
            {
                movementDirection = Vector3.zero;
                return;
            }

            Vector3 desiredDirection = toPlayer / distance;

            // Limit turning so the player can dodge the defender.// Limitamos el giro para que el jugador pueda esquivar al defensor.

            if (movementDirection.sqrMagnitude < 0.001f)
            {
                movementDirection = desiredDirection;
            }
            else
            {
                movementDirection = Vector3.RotateTowards(
                    movementDirection,
                    desiredDirection,
                    turnSpeed * Mathf.Deg2Rad * Time.fixedDeltaTime,
                    0f
                ).normalized;
            }

            // Increase speed each round up to a maximum.// Aumentamos la velocidad por ronda hasta un máximo.

            float speed = startingSpeed
                + (rounds.currentRound - 1) * speedPerRound;

            speed = Mathf.Clamp(
                speed,
                0f,
                Mathf.Max(0f, maximumSpeed)
            );

            // Keep defenders slower than the player's normal speed.// Mantenemos a los defensores más lentos que la velocidad normal del jugador.

            float chaseLimit =
                Mathf.Max(0f, rounds.player.moveSpeed) *
                playerSpeedLimit;

            speed = Mathf.Min(speed, chaseLimit);

            float step = Mathf.Min(
                speed * Time.fixedDeltaTime,
                distance
            );

            Vector3 nextPosition =
                body.position + movementDirection * step;

            // Keep defenders inside the pitch and preserve their height.// Mantenemos a los defensores dentro del campo y conservamos su altura.

            nextPosition.x = Mathf.Clamp(
                nextPosition.x,
                Mathf.Min(minimumX, maximumX),
                Mathf.Max(minimumX, maximumX)
            );

            nextPosition.z = Mathf.Clamp(
                nextPosition.z,
                Mathf.Min(
                    rounds.player.minimum3D.y,
                    rounds.player.maximum3D.y
                ),
                Mathf.Max(
                    rounds.player.minimum3D.y,
                    rounds.player.maximum3D.y
                )
            );

            body.MovePosition(nextPosition);
        }

        public void ResetForAttempt(Vector3 position)
        {
            if (body == null)
            {
                body = GetComponent<Rigidbody>();
            }

            // Reset position and pursuit before the next attempt.// Reiniciamos la posición y la persecución antes del siguiente intento.

            body.position = position;
            movementDirection = Vector3.zero;
            readyTime = Time.time + resetDelay;
        }

        private void OnTriggerEnter(Collider other)
        {
            CheckTackle(other);
        }

        private void OnTriggerStay(Collider other)
        {
            // Also check whether the player lands against the defender.// También comprobamos si aterriza junto al defensor.

            CheckTackle(other);
        }

        private void CheckTackle(Collider other)
        {
            if (!CanAct())
            {
                return;
            }

            PitchMovement player =
                other.GetComponentInParent<PitchMovement>();

            if (player == null || player != rounds.player)
            {
                return;
            }

            PlayerJump jump = player.GetComponent<PlayerJump>();

            // Jumping high enough avoids the tackle.// ES: Saltar con suficiente altura evita el tackle.

            if (jump != null && jump.GetJumpHeight() >= safeJumpHeight)
            {
                return;
            }

            //The manager checks the shield before resetting.// El manager comprueba el escudo antes de reiniciar.

            rounds.RequestTackle(player);
        }
    }
}