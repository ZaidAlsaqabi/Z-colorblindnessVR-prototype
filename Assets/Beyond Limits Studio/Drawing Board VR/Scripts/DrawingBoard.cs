using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static BeyondLimitsStudios.VRInteractables.DrawingBoardUtils;

namespace BeyondLimitsStudios
{
    namespace VRInteractables
    {
        public interface DrawingBoard
        {
            public void Setup();

            public void EnableDrawing(bool value = true);

            public bool IsDrawingEnabled();

            public void StartDrawing(Marker mk, Vector3 pos, float size, Color color);

            public void StartDrawing(Marker mk, MeshVertexInfo[] meshVerticesInfo, Color color);

            public void ReciveDrawingUpdate(Marker mk, Vector3 pos, float size, Color color);

            public void ReciveDrawingUpdate(Marker mk, MeshVertexInfo[] meshVerticesInfo, Color color);

            public void StopDrawing(Marker mk);

            public void StartErasing(Eraser er, BoxCollider collider);

            public void StartErasing(Eraser er, MeshVertexInfo[] meshVerticesInfo);

            public void ReciveErasingUpdate(Eraser er, BoxCollider collider);

            public void ReciveErasingUpdate(Eraser er, MeshVertexInfo[] meshVerticesInfo);

            public void StopErasing(Eraser er);

            public float GetDistanceToBoard(Vector3 position);

            public Vector3 GetPointOnBoard(Vector3 position);
        }
    }
}
