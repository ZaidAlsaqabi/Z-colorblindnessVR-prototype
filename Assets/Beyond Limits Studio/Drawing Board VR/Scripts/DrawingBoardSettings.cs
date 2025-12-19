using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static BeyondLimitsStudios.VRInteractables.DrawingBoardUtils;

namespace BeyondLimitsStudios
{
    namespace VRInteractables
    {
        public class DrawingBoardSettings
        {
            [Tooltip("Static string. Used to get correct texture on DrawingBoard material.")]
            public static string DefaultTextureName = "_BaseMap";

            [Tooltip("Static int. Layer of the drawing board. IMPORTANT: This layer must NOT be included in NormalVisionOverride's 'normalVisionLayers' mask, otherwise drawn colors won't be affected by color blindness filters.")]
            public static int DrawingBoardLayer = 8;
            
            public static bool ValidateColorBlindnessCompatibility()
            {
                int uiLayer = UnityEngine.LayerMask.NameToLayer("UI");
                if (uiLayer != -1 && DrawingBoardLayer == uiLayer)
                {
                    return false;
                }
                return true;
            }

            [Tooltip("Static int. Max number of vertices when using MeshCollider.")]
            public static int MaxMeshColliderVertices = 512;
            [Tooltip("Static int. Max number of contact points when using MeshCollider.")]
            public static int MaxContactPoints = 128;

            [Tooltip("Static Dictionary<Mesh, MeshVertexInfo[]> to keep track of already calculated meshes for markers and erasers.")]
            public static Dictionary<Mesh, MeshVertexInfo[]> computedMeshes = new Dictionary<Mesh, MeshVertexInfo[]>();
        }
    }
}
