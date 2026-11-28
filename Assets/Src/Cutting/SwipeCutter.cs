using System;
using Cutting;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Cutting
{
    public class SwipeCutter : MonoBehaviour
    {
        [SerializeField] private string targetTag = "Cuttable";
        [SerializeField] private float minSwipe = 0.2f;
        [SerializeField] private float cutPower = 2f;

        [SerializeField] private float lineThickness = 0.06f;
        [SerializeField] private float dashDensity = 3f;
        [SerializeField] private Color lineColor = Color.white;

        private LineRenderer lineRenderer;
        private Camera mainCam;
        private Vector2 dragStartWorld;
        private bool isDragging = false;

        void Awake()
        {
            mainCam = Camera.main;
            SetupDashedLineRenderer();
        }

        private void SetupDashedLineRenderer()
        {
            lineRenderer = gameObject.GetComponent<LineRenderer>();
            if (lineRenderer == null) lineRenderer = gameObject.AddComponent<LineRenderer>();

            lineRenderer.positionCount = 2;
            lineRenderer.startWidth = lineThickness;
            lineRenderer.endWidth = lineThickness;
            lineRenderer.textureMode = LineTextureMode.Tile;
            lineRenderer.sortingOrder = 999;
            lineRenderer.enabled = false;

            Texture2D dashTex = new Texture2D(2, 1, TextureFormat.RGBA32, false);
            dashTex.filterMode = FilterMode.Point;
            dashTex.wrapMode = TextureWrapMode.Repeat;
            dashTex.SetPixel(0, 0, Color.white);
            dashTex.SetPixel(1, 0, Color.clear);
            dashTex.Apply();

            Material mat = new Material(Shader.Find("Sprites/Default"));
            mat.mainTexture = dashTex;
            lineRenderer.material = mat;
            lineRenderer.startColor = lineColor;
            lineRenderer.endColor = lineColor;

            lineRenderer.textureScale = new Vector2(dashDensity, 1f);
        }

        void Update()
        {
            if (Mouse.current == null) return;

            if (GameState.deskState != Interaction.DeskState.CUTTING) return;

            if (GameState.selectedTool != Tools.KNIFE)
            {
                if (isDragging)
                {
                    isDragging = false;
                    lineRenderer.enabled = false;
                }
                return;
            }

            Vector2 mouseWorld = mainCam.ScreenToWorldPoint(Mouse.current.position.ReadValue());

            if (Mouse.current.leftButton.wasPressedThisFrame)
            {
                if (Tooling.ToolSystem.IsPointerOverButton(mouseWorld)) return;
                if (Sweets.DraggableSweet.PointerOverFoundSweet(mouseWorld)) return;

                isDragging = true;
                dragStartWorld = mouseWorld;
                lineRenderer.enabled = true;
                lineRenderer.SetPosition(0, new Vector3(dragStartWorld.x, dragStartWorld.y, -1f));
                lineRenderer.SetPosition(1, new Vector3(dragStartWorld.x, dragStartWorld.y, -1f));
            }

            if (isDragging && Mouse.current.leftButton.isPressed)
            {
                lineRenderer.SetPosition(1, new Vector3(mouseWorld.x, mouseWorld.y, -1f));
            }

            if (isDragging && Mouse.current.leftButton.wasReleasedThisFrame)
            {
                isDragging = false;
                lineRenderer.enabled = false;

                if (Vector2.Distance(dragStartWorld, mouseWorld) >= minSwipe)
                {
                    RaycastHit2D[] hits = Physics2D.LinecastAll(dragStartWorld, mouseWorld);
                    foreach (RaycastHit2D hit in hits)
                    {
                        if (hit.collider != null && hit.collider.CompareTag(targetTag))
                        {
                            Cutter.CutAlongLine(hit.collider.gameObject, dragStartWorld, mouseWorld, cutPower);
                        }
                    }
                }
            }
        }
    }
}