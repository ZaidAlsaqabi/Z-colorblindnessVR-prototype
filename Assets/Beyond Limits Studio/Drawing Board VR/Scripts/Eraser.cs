using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static BeyondLimitsStudios.VRInteractables.DrawingBoardUtils;

namespace BeyondLimitsStudios
{
    namespace VRInteractables
    {
        public class Eraser : MonoBehaviour
        {
            [SerializeField]
            [Tooltip("Does the eraser use BoxCollider or MeshCollider.")]
            private bool isBox = true;

            [SerializeField]
            [Tooltip("BoxCollider used to detect collision with board (used only if isBox is enabled).")]
            private BoxCollider boxCollider;
            [SerializeField]
            [Tooltip("MeshCollider used to detect collision with board (used only if isBox is disabled).")]
            private MeshCollider meshCollider;

            private MeshVertexInfo[] verticesInfo;

            private Dictionary<GameObject, DrawingBoard> boards = new Dictionary<GameObject, DrawingBoard>();

            private void Awake()
            {
                if (isBox)
                {
                    if (boxCollider == null)
                    {
                        boxCollider = this.GetComponentInChildren<BoxCollider>();

                        if (boxCollider == null)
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

            private void OnTriggerEnter(Collider other)
            {
                if (other.gameObject.layer == DrawingBoardSettings.DrawingBoardLayer)
                {
                    boards.Add(other.gameObject, other.gameObject.GetComponent<DrawingBoard>());
                    if (isBox)
                        boards[other.gameObject].StartErasing(this, boxCollider);
                    else
                        boards[other.gameObject].StartErasing(this, verticesInfo);
                }
            }

            private void OnTriggerStay(Collider other)
            {
                if (other.gameObject.layer == DrawingBoardSettings.DrawingBoardLayer)
                {
                    if (isBox)
                        boards[other.gameObject].ReciveErasingUpdate(this, boxCollider);
                    else
                        boards[other.gameObject].ReciveErasingUpdate(this, verticesInfo);
                }
            }

            private void OnTriggerExit(Collider other)
            {
                if (other.gameObject.layer == DrawingBoardSettings.DrawingBoardLayer)
                {
                    boards[other.gameObject].StopErasing(this);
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
