using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Guests
{
    [RequireComponent(typeof(SpriteRenderer))]
    public class Guest : MonoBehaviour
    {
        [SerializeField] private float walkSpeed = 2.5f;
        [SerializeField] private float slowDist = 0.5f;
        [SerializeField] private float minSpeed = 0.4f;
        [SerializeField] private float tiltAngle = 5f;
        [SerializeField] private float tiltSpeed = 14f;

        [SerializeField] private bool useOutline = true;
        [SerializeField] private Sprite sprOutline;
        [SerializeField] private Color highlightColor = new Color(0.7f, 1f, 0.7f, 1f);
        [SerializeField] private List<string> thanksPhrases = new List<string>
        {
            "Спасибо, до свидания.",
            "Хорошо, всего доброго.",
            "Спасибо за работу.",
            "Досмотр прошёл быстро, спасибо.",
            "Всё в порядке, я пойду.",
            "Отлично, до свидания."
        };

        [NonSerialized] public GuestEntry guest;

        private SpriteRenderer spriteRenderer;
        private Sprite originalSprite;
        private Color originalColor = Color.white;
        private bool isLeaving = false;
        private bool isWalking = false;

        public bool IsWalking => isWalking;

        private void Awake()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();

            if (guest.sprMain != null)
            {
                spriteRenderer.sprite = guest.sprMain;
            }

            spriteRenderer.color = Color.black;
            originalSprite = spriteRenderer.sprite;
        }

        public void EnterBooth(Vector2 targetPosition)
        {
            StopAllCoroutines();
            StartCoroutine(WalkAndRevealRoutine(targetPosition));
        }

        public void LeaveBooth(Vector2 targetPosition)
        {
            if (isLeaving) return;
            isLeaving = true;
            StartCoroutine(WalkAndHideRoutine(targetPosition));
        }

        public void ApplySkin(Sprite sprMain, Sprite outline)
        {
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();

            if (sprMain != null && spriteRenderer != null)
            {
                spriteRenderer.sprite = sprMain;
                originalSprite = sprMain;
            }

            sprOutline = outline;
        }

        public void SetHighlight(bool state)
        {
            if (isLeaving) return;

            if (useOutline)
            {
                if (sprOutline != null)
                {
                    spriteRenderer.sprite = state ? sprOutline : originalSprite;
                }
                else
                {
                    spriteRenderer.color = state ? highlightColor : originalColor;
                }
            }
            else
            {
                spriteRenderer.color = state ? highlightColor : originalColor;
            }
        }

        public void ReceivePackageAndLeave(bool sayThanks = true)
        {
            if (isLeaving) return;

            SetHighlight(false);
            originalColor = Color.white;
            spriteRenderer.color = Color.white;

            if (!sayThanks)
            {
                if (!Tutorial.TutorialManager.IsTutorialActive)
                {
                    Guests.Handler.GuestLeave();
                }
                return;
            }

            GameObject timerObject = new GameObject("ThanksTimer");
            timerObject.AddComponent<RunCoroutineHelper>().StartHelper(ThankAndLeaveRoutine(timerObject));
        }

        private IEnumerator ThankAndLeaveRoutine(GameObject helperObj)
        {
            string thanksPhrase = "Спасибо!";
            if (thanksPhrases != null && thanksPhrases.Count > 0)
            {
                thanksPhrase = thanksPhrases[UnityEngine.Random.Range(0, thanksPhrases.Count)];
            }

            Dialogues.Handler.NewDialogue(thanksPhrase, Color.black, 25f);
            yield return new WaitUntil(() => !Dialogues.Handler.IsTyping);
            yield return new WaitForSeconds(1.5f);
            Dialogues.Handler.RemoveCurrentDialogue();

            if (this != null) LeaveBooth(Guests.Handler.EndPosition);
            Destroy(helperObj);
        }

        private IEnumerator WalkAndHideRoutine(Vector2 targetPosition)
        {
            isWalking = true;
            float walkTimer = 0f;
            Vector3 targetPos3D = new Vector3(targetPosition.x, targetPosition.y, transform.position.z);
            float totalDistance = Vector2.Distance(transform.position, targetPosition);
            float safetyTimeout = 4f;
            float elapsed = 0f;

            while (Vector2.Distance(transform.position, targetPosition) > 0.01f && elapsed < safetyTimeout)
            {
                elapsed += Time.deltaTime;
                float distance = Vector2.Distance(transform.position, targetPosition);
                float progress = totalDistance > 0f ? 1f - distance / totalDistance : 1f;

                float rampUp = Mathf.Clamp01(progress * (totalDistance / Mathf.Max(slowDist, 0.01f)));
                float speed = Mathf.Max(walkSpeed * rampUp, minSpeed);

                transform.position = Vector3.MoveTowards(
                    transform.position,
                    targetPos3D,
                    speed * Time.deltaTime
                );

                spriteRenderer.color = Color.Lerp(Color.white, Color.black, Mathf.Clamp01(progress));

                walkTimer += Time.deltaTime * tiltSpeed;
                float currentZAngle = Mathf.Sin(walkTimer) * tiltAngle * rampUp;
                transform.rotation = Quaternion.Euler(0f, 0f, currentZAngle);

                yield return null;
            }

            transform.position = targetPos3D;
            transform.rotation = Quaternion.identity;
            spriteRenderer.color = Color.black;
            isWalking = false;

            Boss.ResumeGuestCycle(guest.specialGuest);
        }

        private IEnumerator WalkAndRevealRoutine(Vector2 targetPosition)
        {
            isWalking = true;
            float walkTimer = 0f;
            Vector3 targetPos3D = new Vector3(targetPosition.x, targetPosition.y, transform.position.z);
            float totalDistance = Vector2.Distance(transform.position, targetPosition);

            while (Vector2.Distance(transform.position, targetPosition) > 0.01f)
            {
                float distance = Vector2.Distance(transform.position, targetPosition);
                float slowDown = Mathf.Clamp01(distance / slowDist);
                float speed = Mathf.Max(walkSpeed * slowDown, minSpeed);

                transform.position = Vector3.MoveTowards(
                    transform.position,
                    targetPos3D,
                    speed * Time.deltaTime
                );

                float progress = totalDistance > 0f ? 1f - distance / totalDistance : 1f;
                spriteRenderer.color = Color.Lerp(Color.black, Color.white, Mathf.Clamp01(progress));

                walkTimer += Time.deltaTime * tiltSpeed;
                float currentZAngle = Mathf.Sin(walkTimer) * tiltAngle * slowDown;
                transform.rotation = Quaternion.Euler(0f, 0f, currentZAngle);

                yield return null;
            }

            transform.position = targetPos3D;
            transform.rotation = Quaternion.identity;
            spriteRenderer.color = Color.white;
            originalColor = Color.white;
            originalSprite = spriteRenderer.sprite;
            isWalking = false;

            yield return new WaitForSeconds(0.6f);
            if (guest.specialGuest == false)
            {
                string phrase = string.IsNullOrWhiteSpace(guest.phrase) ? "Здравствуйте!" : guest.phrase;
                Dialogues.Handler.NewDialogue(phrase, Color.black, 25f);
                yield return new WaitUntil(() => !Dialogues.Handler.IsTyping);
                Packages.Handler.NewPackage();
                yield return new WaitForSeconds(1f);
                Dialogues.Handler.RemoveCurrentDialogue();
            }
        }
    }

    public class RunCoroutineHelper : MonoBehaviour
    {
        public void StartHelper(IEnumerator targetRoutine)
        {
            StartCoroutine(targetRoutine);
        }
    }
}
