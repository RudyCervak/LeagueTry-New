using System.Collections;
using UnityEngine;

namespace LeagueTry
{
    [DisallowMultipleComponent]
    public class KickoffSequence : MonoBehaviour
    {
        public Transform kickoffBall;
        public Transform kickoffStart;
        public Transform catchPoint;

        [Min(0f)] public float preparationTime = 0.6f;
        [Min(0.1f)] public float flightDuration = 2.5f;
        [Min(0f)] public float arcHeight = 6f;
        [Min(0f)] public float catchPause = 0.4f;

        public float spinSpeed = 360f;

        public bool IsRunning { get; private set; }

        private RoundManager rounds;
        private bool movementWasEnabled;
        private bool jumpWasEnabled;
        private bool carryingBall;

        private void Awake()
        {
            // Hide the ball until the opening kick begins.// Ocultamos el balón hasta que comienza la patada de saque.

            if (kickoffBall != null)
            {
                kickoffBall.gameObject.SetActive(false);
            }
        }

        public bool BeginKickoff(RoundManager manager)
        {
            if (!isActiveAndEnabled || IsRunning)
            {
                return false;
            }

            // Check all references before locking player controls.// Comprobamos todas las referencias antes de bloquear los controles.

            if (manager == null ||
                manager.player == null ||
                manager.playerJump == null ||
                kickoffBall == null ||
                kickoffStart == null ||
                catchPoint == null)
            {
                Debug.LogError(
                    "Assign Kickoff Ball, Kickoff Start and Catch Point in KickoffSequence.",
                    this
                );

                return false;
            }

            rounds = manager;
            carryingBall = false;
            IsRunning = true;

            movementWasEnabled = rounds.player.enabled;
            jumpWasEnabled = rounds.playerJump.enabled;

            // Defenders also wait because the player's movement is disabled.// Los defensores también esperan porque el movimiento del jugador está desactivado.

            rounds.player.enabled = false;
            rounds.playerJump.enabled = false;

            kickoffBall.position = kickoffStart.position;
            kickoffBall.rotation = kickoffStart.rotation;
            kickoffBall.gameObject.SetActive(true);

            StartCoroutine(PlayKickoff());

            return true;
        }

        private IEnumerator PlayKickoff()
        {
            // Allow a short preparation before launching the ball.// Dejamos una breve preparación antes de lanzar el balón.

            yield return new WaitForSeconds(
                Mathf.Max(0f, preparationTime)
            );

            Vector3 startPosition = kickoffStart.position;
            Vector3 targetPosition = catchPoint.position;

            float duration = Mathf.Max(0.1f, flightDuration);
            float elapsed = 0f;

            // Move the ball along an arc toward the player's hands.// Movemos el balón en un arco hacia las manos del jugador.

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;

                float progress = Mathf.Clamp01(
                    elapsed / duration
                );

                Vector3 position = Vector3.Lerp(
                    startPosition,
                    targetPosition,
                    progress
                );

                position.y +=
                    Mathf.Sin(progress * Mathf.PI) * arcHeight;

                kickoffBall.position = position;

                kickoffBall.Rotate(
                    Vector3.right,
                    spinSpeed * Time.deltaTime,
                    Space.Self
                );

                yield return null;
            }

            // Catch the ball automatically and stop its rotation.// Atrapamos el balón automáticamente y detenemos su rotación.

            carryingBall = true;
            FollowCatchPoint();

            yield return new WaitForSeconds(
                Mathf.Max(0f, catchPause)
            );

            // Resume the attack after receiving the ball.// Reanudamos el ataque después de recibir el balón.

            RestoreControls();
        }

        private void LateUpdate()
        {
            if (!carryingBall ||
                kickoffBall == null ||
                catchPoint == null ||
                rounds == null)
            {
                return;
            }

            // Hide the carried ball during conversions and Game Over.// Ocultamos el balón que lleva el jugador durante las conversiones y Game Over.

            bool showBall =
                !rounds.isConversionActive &&
                !rounds.isGameOver &&
                rounds.player != null &&
                rounds.player.gameObject.activeInHierarchy;

            if (kickoffBall.gameObject.activeSelf != showBall)
            {
                kickoffBall.gameObject.SetActive(showBall);
            }

            if (showBall)
            {
                FollowCatchPoint();
            }
        }

        private void FollowCatchPoint()
        {
            kickoffBall.position = catchPoint.position;
            kickoffBall.rotation = catchPoint.rotation;
        }

        private void RestoreControls()
        {
            if (!IsRunning)
            {
                return;
            }

            IsRunning = false;

            if (rounds == null ||
                rounds.isGameOver ||
                rounds.isConversionActive)
            {
                return;
            }

            if (rounds.player != null)
            {
                rounds.player.enabled = movementWasEnabled;
            }

            if (rounds.playerJump != null)
            {
                rounds.playerJump.enabled = jumpWasEnabled;
            }
        }

        private void OnDisable()
        {
            // Restore controls if the opening sequence is interrupted.// Restauramos los controles si se interrumpe la secuencia inicial.

            StopAllCoroutines();
            RestoreControls();

            carryingBall = false;

            if (kickoffBall != null)
            {
                kickoffBall.gameObject.SetActive(false);
            }
        }
    }
}