using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Interaction
{
    public enum DeskState
    {
        IDLE,
        INTERACTING,
        CUTTING,
    }

    public class DeskInteraction : MonoBehaviour
    {
        [SerializeField] public Sprite sprOutline;
        [SerializeField] public Sprite sprNormal;

        [SerializeField] public GameObject menuObj;
        [NonSerialized] public Collider2D lastHighlighted;

        public List<GameObject> menuObjects = new List<GameObject>();
        private Camera mainCam;

        public void UpdateObjects()
        {
            menuObjects.Clear();
            menuObjects.AddRange(GameObject.FindGameObjectsWithTag("Package"));
            Debug.Log($"Packages on desk: {menuObjects.Count}");
        }

        void Start()
        {
            mainCam = Camera.main;
            UpdateObjects();
        }

        void HandleMouse()
        {
            if (mainCam == null || Mouse.current == null) return;
            if (GameState.deskState != DeskState.INTERACTING && GameState.deskState != DeskState.CUTTING) return;

            Vector2 mouseScreenPos = Mouse.current.position.ReadValue();
            Vector2 mouseWorldPos = mainCam.ScreenToWorldPoint(mouseScreenPos);

            RaycastHit2D hit = Physics2D.Raycast(mouseWorldPos, Vector2.zero);

            if (hit.collider != lastHighlighted && lastHighlighted != null)
            {
                if (lastHighlighted.TryGetComponent<SpriteRenderer>(out SpriteRenderer lastRenderer))
                {
                    lastRenderer.sprite = sprNormal;
                }

                lastHighlighted = null;
            }

            if (hit.collider != null
                && hit.collider.CompareTag("Package")
                && hit.collider.TryGetComponent<SpriteRenderer>(out SpriteRenderer renderer))
            {
                renderer.sprite = sprOutline;
                lastHighlighted = hit.collider;

                bool canOpenMenu = GameState.deskState == DeskState.INTERACTING
                    && !Packages.Package.IsReadyToDrag
                    && !Packages.Package.IsAnyPackageDragging;

                if (canOpenMenu && Mouse.current.leftButton.wasPressedThisFrame)
                {
                    Interaction.Menu menu = menuObj != null ? menuObj.GetComponent<Interaction.Menu>() : null;

                    if (menu != null)
                    {
                        StartCoroutine(RefreshListNextFrame());
                        menu.ToggleMenu();
                    }
                    else
                    {
                        Debug.LogWarning("DeskInteraction: не назначен объект меню досмотра.", this);
                    }
                }
            }
        }

        private IEnumerator RefreshListNextFrame()
        {
            yield return null;
            UpdateObjects();
        }

        void Update()
        {
            HandleMouse();
        }
    }
}
