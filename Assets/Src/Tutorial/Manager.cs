using System.Collections;
using UnityEngine;
using Interaction;

namespace Tutorial
{
    public class TutorialManager : MonoBehaviour
    {
        [SerializeField] private Transform arrowTf;
        [SerializeField] private Vector3 pkgArrowPos = new Vector3(0f, -1.5f, 0f);
        [SerializeField] private Vector3 okArrowPos = new Vector3(2.5f, -2.5f, 0f);
        [SerializeField] private Vector3 guestArrowPos = new Vector3(0f, 1.5f, 0f);

        [SerializeField] private float textSpeed = 25f;

        [SerializeField] public Sprite bossSprite;
        [SerializeField] public Sprite bossOutlineSprite;

        public static bool IsTutorialActive { get; private set; }

        private bool packageOpened;
        private bool menuClosed;

        private void Awake()
        {
            IsTutorialActive = true;
        }

        private void Update()
        {
            if (!IsTutorialActive) return;

            if (Interaction.Menu.IsOpen)
            {
                packageOpened = true;
            }
            else if (packageOpened)
            {
                menuClosed = true;
            }
        }

        private void Start()
        {
            if (!IsTutorialActive) return;

            Guests.Handler.NewGuest(new Guests.GuestEntry
            {
                sprMain = bossSprite,
                sprOutline = bossOutlineSprite,
                specialGuest = true
            });

            StartCoroutine(RunTutorialSequence());
        }

        private IEnumerator RunTutorialSequence()
        {
            IsTutorialActive = true;
            packageOpened = false;
            menuClosed = false;
            SetPointer(false, Vector3.zero);

            yield return new WaitUntil(() => !Guests.Handler.IsCurrentGuestWalking);
            yield return new WaitForSeconds(0.4f);
            yield return Dialogues.Handler.NewDialogue(
                "Проверяйте посылки на скрытые предметы.",
                Color.black,
                textSpeed
            );
            yield return new WaitForSeconds(0.9f);

            yield return Dialogues.Handler.NewDialogue(
                "На стикерах важная информация: что разрешено, а что утилизировать.",
                Color.black,
                textSpeed
            );
            yield return new WaitForSeconds(1f);

            Packages.Handler.NewPackage();
            yield return Dialogues.Handler.NewDialogue(
                "Нажмите на посылку, чтобы начать досмотр.",
                Color.black,
                textSpeed
            );
            SetPointer(true, pkgArrowPos);

            yield return new WaitUntil(() => packageOpened);
            SetPointer(false, Vector3.zero);

            Dialogues.Handler.RemoveCurrentDialogue();

            yield return new WaitUntil(() => menuClosed);

            yield return Dialogues.Handler.NewDialogue(
                "Теперь оттащите посылку гостю.",
                Color.black,
                textSpeed
            );

            if (IsPackageOnDesk())
            {
                SetPointer(true, pkgArrowPos);
                yield return new WaitForSeconds(1f);
                SetPointer(true, guestArrowPos);
            }

            yield return new WaitUntil(() => !IsPackageOnDesk());
            SetPointer(false, Vector3.zero);

            yield return Dialogues.Handler.NewDialogue(
                "Чтобы позвать следующего клиента, позвони в колокольчик.",
                Color.black,
                textSpeed
            );
            yield return new WaitUntil(() => !Dialogues.Handler.IsTyping);
            yield return new WaitForSeconds(1.4f);
            Dialogues.Handler.RemoveCurrentDialogue();

            Guests.Boss.MarkBellExplained();

            yield return Dialogues.Handler.NewDialogue(
                "Отличная работа! Смена началась.",
                Color.black,
                textSpeed
            );
            yield return new WaitForSeconds(1.8f);
            Dialogues.Handler.RemoveCurrentDialogue();

            Guests.Handler.GuestLeave();

            yield return new WaitUntil(() => !Guests.Handler.IsCurrentGuestWalking);

            IsTutorialActive = false;
            GameState.state = GlobalState.WORK;
        }

        private static bool IsPackageOnDesk()
        {
            Packages.Package currentPkg = FindAnyObjectByType<Packages.Package>();
            return currentPkg != null && currentPkg.transform.parent != null;
        }

        private void SetPointer(bool active, Vector3 worldPos)
        {
            if (arrowTf == null) return;
            arrowTf.gameObject.SetActive(active);
            if (active) arrowTf.position = worldPos;
        }
    }
}
