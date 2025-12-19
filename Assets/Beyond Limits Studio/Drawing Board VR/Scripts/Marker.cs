using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static BeyondLimitsStudios.VRInteractables.DrawingBoardUtils;

namespace BeyondLimitsStudios
{
    namespace VRInteractables
    {
        public class Marker : MonoBehaviour
        {
            [SerializeField]
            [Tooltip("Does the marker use SphereCollider or MeshCollider.")]
            private bool isSphere = true;
            [SerializeField]
            [Tooltip("Should size of the marker always be constant or it should vary depending on SphereCollider center distance to board (used only for SphereCollider).")]
            private bool useConstantSize = true;

            [SerializeField]
            [Tooltip("Size of marker if useConstantSize is enabled.")]
            private float size = 0.01f;
            [SerializeField]
            [Tooltip("Color of marker.")]
            private Color color = Color.white;

            [SerializeField]
            [Tooltip("SphereCollider used to detect collision with board (used only if isSphere is enabled).")]
            private SphereCollider sphereCollider;
            [SerializeField]
            [Tooltip("MeshCollider used to detect collision with board (used only if isSphere is disabled).")]
            private MeshCollider meshCollider;

            private MeshVertexInfo[] verticesInfo;

            private Dictionary<GameObject, DrawingBoard> boards = new Dictionary<GameObject, DrawingBoard>();

            private void Awake()
            {
                if (isSphere)
                {
                    if (sphereCollider == null)
                    {
                        sphereCollider = this.GetComponentInChildren<SphereCollider>();

                        if (sphereCollider == null)
                        {
                            this.enabled = false;
                            return;
                        }
                    }
                }
                else
                {
                    if (meshCollider == null)
                    {
                        meshCollider = this.GetComponentInChildren<MeshCollider>();

                        if (meshCollider == null)
                        {
                            this.enabled = false;
                            return;
                        }
                    }                    

                    if (DrawingBoardSettings.computedMeshes.ContainsKey(meshCollider.sharedMesh))
                    {
                        verticesInfo = DrawingBoardSettings.computedMeshes[meshCollider.sharedMesh];
                    }
                    else
                    {
                        verticesInfo = GetMeshVertexInfo(meshCollider);
                        verticesInfo = SimplifyMeshVertexInfo(verticesInfo);

                        DrawingBoardSettings.computedMeshes.Add(meshCollider.sharedMesh, verticesInfo);
                    }

                    if (verticesInfo.Length > DrawingBoardSettings.MaxMeshColliderVertices)
                    {
                        meshCollider.enabled = false;
                    }
                }
            }

            public void SetColor(Color col)
            {
                color = col;
            }
            
            public Color GetColor()
            {
                return color;
            }

            private void OnTriggerEnter(Collider other)
            {
                if (other.gameObject.layer == DrawingBoardSettings.DrawingBoardLayer)
                {
                    DrawingBoard board;

                    if (!other.gameObject.TryGetComponent<DrawingBoard>(out board))
                    {
                    }

                    boards.Add(other.gameObject, board);

                    if (isSphere)
                    {
                        float s;

                        if (useConstantSize)
                        {
                            s = size;
                        }
                        else
                        {
                            float dtb = boards[other.gameObject].GetDistanceToBoard(this.transform.position);
                            float r = sphereCollider.radius * this.transform.localScale.x;
                            s = Mathf.Sqrt(r * r - dtb * dtb);
                        }

                        boards[other.gameObject].StartDrawing(this, this.transform.position, useConstantSize ? size : s, color);
                    }
                    else
                    {
                        boards[other.gameObject].StartDrawing(this, verticesInfo, color);
                    }
                }
            }

            private void OnTriggerStay(Collider other)
            {
                if (other.gameObject.layer == DrawingBoardSettings.DrawingBoardLayer)
                {
                    if (isSphere)
                    {
                        float s;

                        if (useConstantSize)
                        {
                            s = size;
                        }
                        else
                        {
                            float dtb = boards[other.gameObject].GetDistanceToBoard(this.transform.position);
                            float r = sphereCollider.radius * this.transform.localScale.x;

                            s = Mathf.Sqrt(r * r - dtb * dtb);
                        }

                        boards[other.gameObject].ReciveDrawingUpdate(this, this.transform.position, useConstantSize ? size : s, color);
                    }
                    else
                    {
                        boards[other.gameObject].ReciveDrawingUpdate(this, verticesInfo, color);
                    }
                }
            }

            private void OnTriggerExit(Collider other)
            {
                if (other.gameObject.layer == DrawingBoardSettings.DrawingBoardLayer)
                {
                    boards[other.gameObject].StopDrawing(this);
                    boards.Remove(other.gameObject);
                }
            }

            public void DeleteBoard(GameObject go)
            {
                boards.Remove(go);
            }
        }
    }
}
