using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Tooling
{
    public class ToolSystem : MonoBehaviour
    {
        private static ToolSystem instance;

        public const int KnifeUnlockDay = 2;

        [SerializeField] private GameObject descPanel;
        [SerializeField] private TMP_Text descLabel;

        [SerializeField] private Color descColor = new Color(1f, 1f, 1f, 1f);

        private readonly List<ToolSelectionButton> buttons = new List<ToolSelectionButton>();

        private ToolSelectionButton hoveredButton;
        private int appliedDay = -1;

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
        }

        private void Start()
        {
            CollectButtons();
            ApplyDayStateIfNeeded();
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        private void CollectButtons()
        {
            buttons.Clear();

            GameObject[] tagged = GameObject.FindGameObjectsWithTag("ToolSelection");
            foreach (GameObject go in tagged)
            {
                if (go == null) continue;

                ToolSelectionButton button = go.GetComponent<ToolSelectionButton>();
                if (button == null) button = go.AddComponent<ToolSelectionButton>();

                button.Initialize();

                if (!buttons.Contains(button)) buttons.Add(button);
            }
        }

        private void Update()
        {
            ApplyDayStateIfNeeded();

            if (Mouse.current == null) return;

            bool cutting = GameState.deskState == Interaction.DeskState.CUTTING;
            Vector3 mouseWorld = GetMouseWorld();

            UpdateHover(cutting, mouseWorld);

            if (hoveredButton != null
                && cutting
                && Mouse.current.leftButton.wasPressedThisFrame)
            {
                SelectToolInternal(hoveredButton.Tool);
            }
        }

        public static bool IsToolUnlocked(Tools tool)
        {
            int day = Mathf.Max(1, GameState.dayNumber);

            switch (tool)
            {
                case Tools.HAND:
                    return true;
                case Tools.KNIFE:
                    return day >= KnifeUnlockDay;
                default:
                    return false;
            }
        }

        private void ApplyDayStateIfNeeded()
        {
            int day = Mathf.Max(1, GameState.dayNumber);
            if (day == appliedDay) return;

            int previousDay = appliedDay;
            appliedDay = day;

            bool selectionAvailable = false;

            for (int i = 0; i < buttons.Count; i++)
            {
                ToolSelectionButton button = buttons[i];
                if (button == null) continue;

                bool unlocked = IsToolUnlocked(button.Tool);
                if (button.gameObject.activeSelf != unlocked)
                {
                    button.gameObject.SetActive(unlocked);
                }

                if (unlocked && button.Tool == GameState.selectedTool)
                {
                    selectionAvailable = true;
                }
            }

            if (!selectionAvailable)
            {
                SelectToolInternal(Tools.HAND);
            }
            else
            {
                for (int i = 0; i < buttons.Count; i++)
                {
                    ToolSelectionButton button = buttons[i];
                    if (button != null) button.SetSelected(button.Tool == GameState.selectedTool);
                }
            }

            if (previousDay >= 0 && day == KnifeUnlockDay && previousDay < KnifeUnlockDay)
            {
                SelectToolInternal(Tools.KNIFE);
            }
        }

        private void UpdateHover(bool cutting, Vector3 mouseWorld)
        {
            ToolSelectionButton newHovered = null;

            if (cutting)
            {
                for (int i = 0; i < buttons.Count; i++)
                {
                    ToolSelectionButton button = buttons[i];
                    if (button == null || !button.isActiveAndEnabled) continue;
                    if (!button.IsPointerOver(mouseWorld)) continue;

                    newHovered = button;
                    break;
                }
            }

            if (newHovered != hoveredButton)
            {
                if (hoveredButton != null) hoveredButton.SetHovered(false);
                hoveredButton = newHovered;
                if (hoveredButton != null) hoveredButton.SetHovered(true);
            }

            if (descLabel == null) return;

            if (hoveredButton != null)
            {
                descLabel.text = hoveredButton.Description;
                descLabel.color = descColor;
            }
            else
            {
                descLabel.text = string.Empty;
            }

            if (descPanel != null)
            {
                descPanel.SetActive(hoveredButton != null);
            }
        }

        private void SelectToolInternal(Tools tool)
        {
            GameState.selectedTool = tool;

            for (int i = 0; i < buttons.Count; i++)
            {
                ToolSelectionButton button = buttons[i];
                if (button == null) continue;

                button.SetSelected(button.Tool == tool);
            }
        }

        public static void SelectTool(Tools tool)
        {
            if (instance != null) instance.SelectToolInternal(tool);
            else GameState.selectedTool = tool;
        }

        public static bool IsPointerOverButton(Vector3 worldPoint)
        {
            if (instance == null) return false;

            for (int i = 0; i < instance.buttons.Count; i++)
            {
                ToolSelectionButton button = instance.buttons[i];
                if (button == null || !button.isActiveAndEnabled) continue;
                if (button.IsPointerOver(worldPoint)) return true;
            }

            return false;
        }

        private Vector3 GetMouseWorld()
        {
            Camera cam = Camera.main;
            if (cam == null) return Vector3.zero;

            Vector2 screen = Mouse.current.position.ReadValue();
            float depth = Mathf.Abs(cam.transform.position.z);
            Vector3 world = cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, depth));
            world.z = 0f;
            return world;
        }

    }
}
