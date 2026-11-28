using System.Collections;
using UnityEngine;

namespace Guests
{
    public class Boss : MonoBehaviour
    {
        private static string pendingMessage;

        [SerializeField] private float walkSpeed = 2.5f;
        [SerializeField] private float tiltAngle = 4f;
        [SerializeField] private float tiltSpeed = 12f;

        [SerializeField] private float textSpeed = 25f;
        [SerializeField] private float postTextDelay = 2.5f;

        private bool manualStart;

        public static bool HasPendingScolding => !string.IsNullOrEmpty(pendingMessage);

        public static void QueueScolding(string message)
        {
            if (string.IsNullOrWhiteSpace(message)) return;
            pendingMessage = message;
        }

        private const string BellHint = "Гость ушёл. Позвоните в колокольчик, чтобы позвать следующего.";
        private static bool bellExplained;

        public static void ResetState()
        {
            pendingMessage = null;
            bellExplained = false;
        }

        public static void MarkBellExplained()
        {
            bellExplained = true;
        }

        public static void ResumeGuestCycle(bool fromTutorialBoss = false)
        {
            if (fromTutorialBoss) return;

            if (Tutorial.TutorialManager.IsTutorialActive) return;

            if (!HasPendingScolding && GameServices.Current.DayCycle != null && GameServices.Current.DayCycle.IsDayEnding)
            {
                GameState.GuestCycle();
                return;
            }

            if (!HasPendingScolding && !bellExplained)
            {
                bellExplained = true;
                QueueScolding(BellHint);
            }

            if (!HasPendingScolding)
            {
                GameState.GuestCycle();
                return;
            }

            GameObject host = new GameObject("BossArrival");
            host.AddComponent<Boss>();
        }

        public static IEnumerator Briefing(string message)
        {
            if (string.IsNullOrWhiteSpace(message)) yield break;

            GameObject host = new GameObject("BossBriefing");
            Boss boss = host.AddComponent<Boss>();
            boss.manualStart = true;

            yield return boss.RunVisit(message, advanceCycle: false);

            if (host != null) Destroy(host);
        }

        private void Start()
        {
            if (manualStart) return;

            string message = pendingMessage;
            pendingMessage = null;
            StartCoroutine(RunVisit(message, advanceCycle: true));
        }

        private IEnumerator RunVisit(string message, bool advanceCycle)
        {
            GameState.deskState = Interaction.DeskState.IDLE;

            GameObject bossObject = CreateBossObject();

            if (bossObject == null)
            {
                if (advanceCycle) FinishVisit();
                else GameState.deskState = Interaction.DeskState.INTERACTING;
                yield break;
            }

            Transform bossTransform = bossObject.transform;
            SpriteRenderer bossRenderer = bossObject.GetComponent<SpriteRenderer>();

            yield return WalkRoutine(bossTransform, bossRenderer, Handler.SpawnPosition, Handler.MiddlePosition, fadeIn: true);

            if (!string.IsNullOrWhiteSpace(message))
            {
                Dialogues.Handler.NewDialogue(message, Color.black, textSpeed);
                yield return new WaitUntil(() => !Dialogues.Handler.IsTyping);
                yield return new WaitForSeconds(postTextDelay);
                Dialogues.Handler.RemoveCurrentDialogue();
            }

            yield return WalkRoutine(bossTransform, bossRenderer, Handler.MiddlePosition, Handler.EndPosition, fadeIn: false);

            if (bossObject != null) Destroy(bossObject);

            if (advanceCycle) FinishVisit();
            else GameState.deskState = Interaction.DeskState.INTERACTING;
        }

        private static void FinishVisit()
        {
            GameState.deskState = Interaction.DeskState.INTERACTING;
            GameState.GuestCycle();
        }

        private static GameObject CreateBossObject()
        {
            GameObject background = GameServices.Current.Background;
            Transform parent = background != null ? background.transform : null;

            GameObject prefab = Handler.GuestPrefab;
            GameObject bossObject;

            if (prefab != null)
            {
                bossObject = Instantiate(prefab, Handler.SpawnPosition, Quaternion.identity, parent);
                bossObject.name = "Boss";
            }
            else
            {
                Debug.LogWarning("Guests.Boss: префаб гостя не назначен, начальник появится без спрайта.");
                bossObject = new GameObject("Boss", typeof(SpriteRenderer));
                bossObject.transform.SetParent(parent, false);
                bossObject.transform.position = Handler.SpawnPosition;
            }

            Sprite sprite = FindBossSprite();
            if (sprite != null && bossObject.TryGetComponent(out SpriteRenderer renderer))
            {
                renderer.sprite = sprite;
            }

            if (bossObject.TryGetComponent(out SpriteRenderer bossRenderer))
            {
                bossRenderer.color = Color.black;
            }

            return bossObject;
        }

        private static Sprite FindBossSprite()
        {
            Tutorial.TutorialManager tutorial = GameServices.Current.Tutorial;
            return tutorial != null ? tutorial.bossSprite : null;
        }

        private IEnumerator WalkRoutine(
            Transform target,
            SpriteRenderer renderer,
            Vector2 from,
            Vector2 to,
            bool fadeIn)
        {
            if (target == null) yield break;

            Vector3 end = new Vector3(to.x, to.y, target.position.z);
            target.position = new Vector3(from.x, from.y, end.z);

            float totalDistance = Vector2.Distance(target.position, end);
            float tiltTimer = 0f;
            float elapsed = 0f;
            const float safetyTimeout = 8f;

            while (Vector2.Distance(target.position, end) > 0.01f && elapsed < safetyTimeout)
            {
                elapsed += Time.deltaTime;

                float remaining = Vector2.Distance(target.position, end);
                float progress = totalDistance > 0.001f ? 1f - remaining / totalDistance : 1f;

                target.position = Vector3.MoveTowards(target.position, end, walkSpeed * Time.deltaTime);

                if (renderer != null)
                {
                    renderer.color = fadeIn
                        ? Color.Lerp(Color.black, Color.white, Mathf.Clamp01(progress))
                        : Color.Lerp(Color.white, Color.black, Mathf.Clamp01(progress));
                }

                tiltTimer += Time.deltaTime * tiltSpeed;
                float tilt = Mathf.Sin(tiltTimer) * tiltAngle * (1f - Mathf.Clamp01(progress));
                target.rotation = Quaternion.Euler(0f, 0f, tilt);

                yield return null;
            }

            if (target == null) yield break;

            target.position = end;
            target.rotation = Quaternion.identity;

            if (renderer != null)
            {
                renderer.color = fadeIn ? Color.white : Color.black;
            }
        }
    }
}
