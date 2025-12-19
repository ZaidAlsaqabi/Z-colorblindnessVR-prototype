using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using static BeyondLimitsStudios.VRInteractables.DrawingBoardUtils;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace BeyondLimitsStudios
{
    namespace VRInteractables
    {
        public class DrawingBoardTexture : MonoBehaviour, DrawingBoard
        {
            [SerializeField]
            [Tooltip("The value determines if you can draw on the board. DO NO CHANGE THAT VALUE AT RUNTIME. Use EnableDrawing(bool value) function instead.")]
            private bool drawingEnabled = true;

            [Tooltip("Object on which you want to render image.")]
            private Transform drawObject;

            [SerializeField]
            [Tooltip("Determines where the image png file will be save when you call SaveTextureToFile() function with no parameters.")]
            private string filePath = "";
            [SerializeField]
            [Tooltip("Determines how the image png file will be called when you call SaveTextureToFile() function with no parameters (.png extension is added automatically).")]
            private string fileName = "";

            [SerializeField]
            [Tooltip("If you want to use different shader than default HDRP, URP or Built-in render pipeline material you need to enter color texture property name here.")]
            private string textureName = "";

            [SerializeField]
            [Tooltip("Sets color of board background. When erasing the color will be applied to texture. Set to white (1,1,1,1) for whiteboard appearance.")]
            private Color backgroundColor = new Color(1f, 1f, 1f, 1f);

            [SerializeField]
            [Tooltip("Determines if sourceTexture will be applied to the board on setup.")]
            private bool useSourceTexture = false;

            [SerializeField]
            [Tooltip("Image that will be applied to board on setup if useSourceTexture is enabled.")]
            private Texture2D sourceTexture;

            [Tooltip("If you don't want to create new RenderTexture on setup you can use one already created.")]
            private RenderTexture renderTexture;

            private int cornersBufferSize = 64;
            private ComputeBuffer cornersBuffer;

            [Tooltip("If enabled OnDrawGizmos will draw wireless spheres in corners of board.")]
            private bool debug = false;

            [SerializeField]
            [Tooltip("Determines minimal distance that marker has to move to update board if using SphereCollider on marker.")]
            private float drawUpdateThreshold = 0.001f;

            [SerializeField]
            [Tooltip("Determines width (x value) of render texture created on setup. ResolutionY (height) is calculated automatically so pixels are even size.")]
            private int resolutionX = 256;

            private int resolutionY;

            [SerializeField]
            private Dictionary<Marker, Vector3> drawInfo = new Dictionary<Marker, Vector3>();

            [SerializeField]
            private Dictionary<Marker, Vector2Int[]> meshDrawInfo = new Dictionary<Marker, Vector2Int[]>();

            [SerializeField]
            private Dictionary<Eraser, Vector2Int[]> eraseInfo = new Dictionary<Eraser, Vector2Int[]>();

            private Vector3[] corners = new Vector3[4];
            private Plane plane;

            List<Vector2Int> verticesOnTexture = new List<Vector2Int>();
            Vector2Int[] currentVertices = new Vector2Int[128];
            List<Vector2Int> currentVerticesList = new List<Vector2Int>();

            [SerializeField]
            [Tooltip("Reference to compute shader used for calculations. Don't change it. It should always be DrawingBoardComputeShader.")]
            private ComputeShader computeShader;

            private bool isInitialized = false;

            private void Awake()
            {
            }
            
            private void Start()
            {
                if (!isInitialized)
            {
                Setup();
                    isInitialized = true;
                }
            }

            private float lastFilterType = -1f;
            private float lastIntensity = -1f;
            
                                                                        private void UpdateMaterialColorBlindnessParameters()
            {
                if (drawObject == null)
                    return;
                
                Renderer renderer = drawObject.GetComponent<Renderer>();
                if (renderer == null || renderer.material == null)
                    return;
                
                Material mat = renderer.material;
                
                float filterType = 0f;
                float intensity = 0f;
                
                if (ColorBlindnessManager.Instance != null)
                {
                    filterType = ColorBlindnessManager.Instance.GetFilterTypeAsInt();
                    intensity = ColorBlindnessManager.Instance.filterIntensity;
                }

                if (Mathf.Abs(filterType - lastFilterType) > 0.01f)
                {
                    mat.SetFloat("_FilterType", filterType);
                    lastFilterType = filterType;
                }
                
                if (Mathf.Abs(intensity - lastIntensity) > 0.01f)
                {
                    mat.SetFloat("_Intensity", intensity);
                    lastIntensity = intensity;
                }
            }
            
            private void LateUpdate()
            {
                if (Time.frameCount <= 1)
                    return;
                    
                UpdateMaterialColorBlindnessParameters();
            }

            public void Setup()
            {
                this.gameObject.layer = DrawingBoardSettings.DrawingBoardLayer;
                
                DrawingBoardSettings.ValidateColorBlindnessCompatibility();
                
                if (backgroundColor.r <= 0.01f && backgroundColor.g <= 0.01f && backgroundColor.b <= 0.01f)
                {
                    backgroundColor = Color.white;
                }
                
                if (backgroundColor.r < 0.01f || backgroundColor.g < 0.01f || backgroundColor.b < 0.01f)
                {
                    backgroundColor = Color.white;
                }

                if (drawObject == null)
                {
                    drawObject = this.transform;
                }

                int i = 0;
                foreach (var item in this.GetComponent<MeshCollider>().sharedMesh.vertices)
                {
                    corners[i] = item;
                    i++;
                }

                if (useSourceTexture)
                {
                    if (sourceTexture == null)
                    {

                        CreateEmptyBoard();
                    }
                    else
                    {
                        SetRenderTexture(sourceTexture);
                    }
                }
                else
                {
                    CreateEmptyBoard();
                }

                Material boardMaterial = drawObject.GetComponent<Renderer>().material;
                
                if (boardMaterial.HasProperty("_BaseColor"))
                {
                    boardMaterial.SetColor("_BaseColor", Color.white);
                }
                
                if (string.IsNullOrEmpty(textureName))
                {
                    boardMaterial.SetTexture(DrawingBoardSettings.DefaultTextureName, renderTexture);
                }
                else
                {
                    boardMaterial.SetTexture(textureName, renderTexture);
                }
                
                cornersBuffer = new ComputeBuffer(cornersBufferSize, sizeof(int) * 2);
            }

            public void EnableDrawing(bool value = true)
            {
                drawingEnabled = value;

                if (value == false)
                {
                    List<Marker> list = new List<Marker>();

                    foreach (var marker in drawInfo)
                    {
                        list.Add(marker.Key);
                    }

                    foreach (var marker in meshDrawInfo)
                    {
                        list.Add(marker.Key);
                    }

                    foreach (var marker in list)
                    {
                        marker.DeleteBoard(this.gameObject);
                        StopDrawing(marker);
                    }

                    List<Eraser> list2 = new List<Eraser>();

                    foreach (var eraser in eraseInfo)
                    {
                        list2.Add(eraser.Key);
                    }

                    foreach (var eraser in list2)
                    {
                        eraser.DeleteBoard(this.gameObject);
                        StopErasing(eraser);
                    }
                }
            }

            public bool IsDrawingEnabled()
            {
                return drawingEnabled;
            }
            
                                                public bool HasActiveDrawings()
            {
                int drawInfoCount = (drawInfo != null ? drawInfo.Count : 0);
                int meshDrawInfoCount = (meshDrawInfo != null ? meshDrawInfo.Count : 0);
                bool hasDrawings = drawInfoCount > 0 || meshDrawInfoCount > 0;
                
                return hasDrawings;
            }

                                                public void CreateEmptyBoard()
            {
                if (renderTexture == null)
                {
                    float proportion = Vector3.Distance(this.transform.TransformPoint(corners[2]), this.transform.TransformPoint(corners[0])) / Vector3.Distance(this.transform.TransformPoint(corners[1]), this.transform.TransformPoint(corners[0]));
                    resolutionY = (int)(resolutionX * proportion);
                    renderTexture = new RenderTexture(resolutionX, resolutionY, 32);
                    renderTexture.enableRandomWrite = true;
                    renderTexture.Create();
                    
                    InitializeRenderTextureWithWhite();
                }
                else
                {
                    resolutionX = renderTexture.width;
                    resolutionY = renderTexture.height;
                    renderTexture.enableRandomWrite = true;
                    
                    ClearBoard();
                }
            }
            
                                                            private static Texture2D staticWhiteTexture = null;
            
            private void InitializeRenderTextureWithWhite()
            {
                if (renderTexture == null) return;
                
                Color initColor = backgroundColor;
                if (initColor.r <= 0.01f && initColor.g <= 0.01f && initColor.b <= 0.01f)
                {
                    initColor = Color.white;
                }
                
                if (staticWhiteTexture == null)
                {
                    staticWhiteTexture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
                    staticWhiteTexture.SetPixel(0, 0, Color.white);
                    staticWhiteTexture.Apply();
                }
                
                Graphics.Blit(staticWhiteTexture, renderTexture);
            }

            public void SetRenderTexture(Texture2D tex, bool resize = false)
            {
                SetImage(tex, resize);
            }

                                                                        public void SetImage(Texture2D tex, bool resize = false)
            {
                if (tex == null)
                {

                    return;
                }

                if (renderTexture == null || (resize && (renderTexture.width != tex.width || renderTexture.height != tex.height)))
                {
                    if (resize)
                    {
                        resolutionX = tex.width;
                        resolutionY = tex.height;
                    }
                    else
                    {
                        float proportion = Vector3.Distance(this.transform.TransformPoint(corners[2]), this.transform.TransformPoint(corners[0])) / Vector3.Distance(this.transform.TransformPoint(corners[1]), this.transform.TransformPoint(corners[0]));
                        resolutionY = (int)(resolutionX * proportion);
                    }
                    
                    if (renderTexture != null)
                    {
                        renderTexture.Release();
                    }

                    renderTexture = new RenderTexture(resolutionX, resolutionY, 32);
                    renderTexture.enableRandomWrite = true;
                    renderTexture.Create();
                    if (string.IsNullOrEmpty(textureName))
                    {
                        drawObject.GetComponent<Renderer>().material.SetTexture(DrawingBoardSettings.DefaultTextureName, renderTexture);
                    }
                    else
                    {
                        drawObject.GetComponent<Renderer>().material.SetTexture(textureName, renderTexture);
                    }
                }
                
                Graphics.Blit(tex, renderTexture);
            }

            public Texture2D GetSourceTexture()
            {
                return sourceTexture;
            }

                                                public Color GetBackgroundColor()
            {
                return backgroundColor;
            }

                                                public void SetBackgroundColor(Color col)
            {
                backgroundColor = col;
            }

                                                            public void ClearBoard()
            {
                if (renderTexture == null)
                {

                    return;
                }
                
                Color clearColor = backgroundColor;
                if (clearColor.r <= 0.01f && clearColor.g <= 0.01f && clearColor.b <= 0.01f)
                {
                    clearColor = Color.white;
                    backgroundColor = Color.white;
                }
                
                if (staticWhiteTexture == null)
                {
                    staticWhiteTexture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
                    staticWhiteTexture.SetPixel(0, 0, Color.white);
                    staticWhiteTexture.Apply();
                }
                
                Graphics.Blit(staticWhiteTexture, renderTexture);
            }
                        
            public void StartDrawing(Marker mk, Vector3 pos, float size, Color color)
            {
                if (!drawingEnabled)
                {

                    return;
                }

                if (drawInfo.ContainsKey(mk))
                {

                }

                pos = ProjectPointOnPlane(this.transform.TransformPoint(corners[0]), this.transform.TransformPoint(corners[1]), this.transform.TransformPoint(corners[2]), pos);
                Vector3 position = this.transform.InverseTransformPoint(pos);

                Draw(position, size, color);

                drawInfo.Add(mk, position);

            }
                        
            public void StartDrawing(Marker mk, MeshVertexInfo[] meshVerticesInfo, Color color)
            {

                if (!drawingEnabled)
                {
                    return;
                }

                int c = GetVerticesOnTexture(meshVerticesInfo, mk.transform, ref currentVertices);

                Draw(currentVertices, c, color);

                meshDrawInfo.Add(mk, new Vector2Int[c]);

                for (int i = 0; i < c; i++)
                {
                    meshDrawInfo[mk][i] = currentVertices[i];
                }
            }
                        
            public void ReciveDrawingUpdate(Marker mk, Vector3 pos, float size, Color color)
            {
                if (!drawingEnabled)
                    return;

                pos = ProjectPointOnPlane(this.transform.TransformPoint(corners[0]), this.transform.TransformPoint(corners[1]), this.transform.TransformPoint(corners[2]), pos);
                Vector3 position = this.transform.InverseTransformPoint(pos);

                if (drawInfo[mk] == position)
                {
                    return;
                }

                if (Vector3.SqrMagnitude(drawInfo[mk] - position) < drawUpdateThreshold * drawUpdateThreshold)
                {
                    return;
                }

                Draw(position, size, color, drawInfo[mk]);

                drawInfo[mk] = position;
            }
                        
            public void ReciveDrawingUpdate(Marker mk, MeshVertexInfo[] meshVerticesInfo, Color color)
            {
                if (!drawingEnabled)
                    return;

                int c = GetVerticesOnTexture(meshVerticesInfo, mk.transform, ref currentVertices);

                if (c == meshDrawInfo[mk].Length)
                {
                    bool isDifferent = false;

                    for (int i = 0; i < meshDrawInfo[mk].Length; i++)
                    {
                        if (currentVertices[i] != meshDrawInfo[mk][i])
                        {
                            isDifferent = true;
                            break;
                        }
                    }

                    if (!isDifferent)
                    {
                        return;
                    }
                }

                Draw(currentVertices, c, color, meshDrawInfo[mk]);

                if (meshDrawInfo[mk].Length != c)
                {
                    meshDrawInfo[mk] = new Vector2Int[c];
                }

                for (int i = 0; i < c; i++)
                {
                    meshDrawInfo[mk][i] = currentVertices[i];
                }
            }
                        
            public void StopDrawing(Marker mk)
            {
                if (!drawingEnabled)
                    return;

                bool removed = false;
                if (drawInfo.ContainsKey(mk))
                {
                    drawInfo.Remove(mk);
                    removed = true;
                }

                if (meshDrawInfo.ContainsKey(mk))
                {
                    meshDrawInfo.Remove(mk);
                    removed = true;
                }
                
                if (removed)
                {

                }
            }
                        
            public void StartErasing(Eraser er, BoxCollider collider)
            {
                if (!drawingEnabled)
                    return;

                if (backgroundColor.r <= 0.01f && backgroundColor.g <= 0.01f && backgroundColor.b <= 0.01f)
                {
                    backgroundColor = Color.white;
                }

                int c = GetVerticesOnTexture(collider, ref currentVertices);

                Erase(currentVertices, c);

                eraseInfo.Add(er, new Vector2Int[c]);

                for (int i = 0; i < c; i++)
                {
                    eraseInfo[er][i] = currentVertices[i];
                }

            }
                        
            public void StartErasing(Eraser er, MeshVertexInfo[] meshVerticesInfo)
            {
                if (!drawingEnabled)
                    return;

                if (backgroundColor.r <= 0.01f && backgroundColor.g <= 0.01f && backgroundColor.b <= 0.01f)
                {
                    backgroundColor = Color.white;
                }

                int c = GetVerticesOnTexture(meshVerticesInfo, er.transform, ref currentVertices);

                Erase(currentVertices, c);

                eraseInfo.Add(er, new Vector2Int[c]);

                for (int i = 0; i < c; i++)
                {
                    eraseInfo[er][i] = currentVertices[i];
                }
            }
                        
            public void ReciveErasingUpdate(Eraser er, BoxCollider collider)
            {
                if (!drawingEnabled)
                    return;

                if (backgroundColor.r <= 0.01f && backgroundColor.g <= 0.01f && backgroundColor.b <= 0.01f)
                {
                    backgroundColor = Color.white;
                }

                int c = GetVerticesOnTexture(collider, ref currentVertices);

                if (c == eraseInfo[er].Length)
                {
                    bool isDifferent = false;

                    for (int i = 0; i < eraseInfo[er].Length; i++)
                    {
                        if (currentVertices[i] != eraseInfo[er][i])
                        {
                            isDifferent = true;
                            break;
                        }
                    }

                    if (!isDifferent)
                    {
                        return;
                    }
                }

                Erase(currentVertices, c, eraseInfo[er]);

                if (eraseInfo[er].Length != c)
                {
                    eraseInfo[er] = new Vector2Int[c];
                }

                for (int i = 0; i < c; i++)
                {
                    eraseInfo[er][i] = currentVertices[i];
                }

            }
                        
            public void ReciveErasingUpdate(Eraser er, MeshVertexInfo[] meshVerticesInfo)
            {
                if (!drawingEnabled)
                    return;

                if (backgroundColor.r <= 0.01f && backgroundColor.g <= 0.01f && backgroundColor.b <= 0.01f)
                {
                    backgroundColor = Color.white;
                }

                int c = GetVerticesOnTexture(meshVerticesInfo, er.transform, ref currentVertices);

                if (c == eraseInfo[er].Length)
                {
                    bool isDifferent = false;

                    for (int i = 0; i < eraseInfo[er].Length; i++)
                    {
                        if (currentVertices[i] != eraseInfo[er][i])
                        {
                            isDifferent = true;
                            break;
                        }
                    }

                    if (!isDifferent)
                    {
                        return;
                    }
                }

                Erase(currentVertices, c, eraseInfo[er]);

                if (eraseInfo[er].Length != c)
                {
                    eraseInfo[er] = new Vector2Int[c];
                }

                for (int i = 0; i < c; i++)
                {
                    eraseInfo[er][i] = currentVertices[i];
                }
            }
                        
            public void StopErasing(Eraser er)
            {
                if (!drawingEnabled)
                    return;

                if (cornersBuffer.count > cornersBufferSize)
                {

                    cornersBuffer.Release();
                    cornersBuffer = new ComputeBuffer(cornersBufferSize, sizeof(int) * 2);
                }

                eraseInfo.Remove(er);
            }
                        
            public float GetDistanceToBoard(Vector3 position)
            {
                return Vector3.Distance(position, GetPointOnBoard(position));
            }
                        
            public Vector3 GetPointOnBoard(Vector3 position)
            {
                return ProjectPointOnPlane(this.transform.TransformPoint(corners[0]), this.transform.TransformPoint(corners[1]), this.transform.TransformPoint(corners[2]), position);
            }

                                                public bool SaveTextureToFile()
            {
                return SaveImage();
            }

                                                                        public bool SaveTextureToFile(string path, string name)
            {
                return SaveImage(path, name);
            }

                                                public bool SaveImage()
            {
                if (string.IsNullOrEmpty(filePath) || string.IsNullOrEmpty(fileName))
                {

                    return false;
                }

                return SaveImage(filePath, fileName);
            }

                                                                        public bool SaveImage(string path, string name)
            {
                if (string.IsNullOrEmpty(path) || string.IsNullOrEmpty(name))
                {

                    return false;
                }

                if (!Directory.Exists(path))
                {

                    return false;
                }

                if (renderTexture == null)
                {

                    return false;
                }

                byte[] bytes = GetTexture().EncodeToPNG();

                File.WriteAllBytes(Path.Combine(path, (name + ".png")), bytes);

                return true;
            }

                                                            public Texture2D GetTexture()
            {
                if (renderTexture == null)
                    return null;

                Texture2D result = new Texture2D(renderTexture.width, renderTexture.height, TextureFormat.RGBA32, false);

                RenderTexture.active = renderTexture;

                result.ReadPixels(new Rect(0, 0, result.width, result.height), 0, 0);

                RenderTexture.active = null;
                return result;
            }

                                                                        private void Erase(Vector2Int[] currentVertices, Vector2Int[] lastVertices = null)
            {
                verticesOnTexture.Clear();

                foreach (var item in currentVertices)
                {
                    verticesOnTexture.Add(item);
                }

                Color eraseColor = Color.white;
                if (backgroundColor.r > 0.01f && backgroundColor.g > 0.01f && backgroundColor.b > 0.01f)
                {
                    eraseColor = backgroundColor;
                }
                else
                {
                    eraseColor = Color.white;
                    backgroundColor = Color.white;
                }

                if (lastVertices == null)
                {
                    ConvexHull(ref verticesOnTexture);

                    SetPixelsInPolygonCS(renderTexture, verticesOnTexture, eraseColor, computeShader, ref cornersBuffer);
                }
                else
                {
                    foreach (var item in lastVertices)
                    {
                        verticesOnTexture.Add(item);
                    }

                    ConvexHull(ref verticesOnTexture);

                    SetPixelsInPolygonCS(renderTexture, verticesOnTexture, eraseColor, computeShader, ref cornersBuffer);
                }
            }

                                                                                    private void Erase(Vector2Int[] currentVertices, int count, Vector2Int[] lastVertices = null)
            {
                verticesOnTexture.Clear();

                for (int i = 0; i < count; i++)
                {
                    verticesOnTexture.Add(currentVertices[i]);
                }

                Color eraseColor = Color.white;
                if (backgroundColor.r > 0.01f && backgroundColor.g > 0.01f && backgroundColor.b > 0.01f)
                {
                    eraseColor = backgroundColor;
                }
                else
                {
                    eraseColor = Color.white;
                    backgroundColor = Color.white;
                }

                if (lastVertices == null)
                {
                    ConvexHull(ref verticesOnTexture);

                    SetPixelsInPolygonCS(renderTexture, verticesOnTexture, eraseColor, computeShader, ref cornersBuffer);
                }
                else
                {
                    foreach (var item in lastVertices)
                    {
                        verticesOnTexture.Add(item);
                    }

                    ConvexHull(ref verticesOnTexture);

                    SetPixelsInPolygonCS(renderTexture, verticesOnTexture, eraseColor, computeShader, ref cornersBuffer);
                }
            }

                                                                        private Vector2Int[] GetVerticesOnTexture(BoxCollider collider)
            {
                verticesOnTexture.Clear();
                foreach (var item in GetContactPoints(collider, this.transform, corners))
                {
                    Vector2Int posOnTexture = GetPointOnTextureByWorldCoordinates(item, this.transform, corners, resolutionX, resolutionY);
                    verticesOnTexture.Add(posOnTexture);
                }

                verticesOnTexture = OrderVertices(verticesOnTexture);

                return verticesOnTexture.ToArray();
            }

            Vector3[] contactPointsBuffer = new Vector3[DrawingBoardSettings.MaxContactPoints];
                                                                        private int GetVerticesOnTexture(BoxCollider collider, ref Vector2Int[] result)
            {
                int c = GetContactPoints(collider, this.transform, corners, ref contactPointsBuffer);
                for (int i = 0; i < c; i++)
                {
                    Vector2Int posOnTexture = GetPointOnTextureByWorldCoordinates(contactPointsBuffer[i], this.transform, corners, resolutionX, resolutionY);
                    result[i] = (posOnTexture);
                }

                return c;
            }

                                                                                    private Vector2Int[] GetVerticesOnTexture(MeshVertexInfo[] meshVerticesInfo, Transform markerTransform)
            {
                verticesOnTexture.Clear();

                foreach (var item in GetContactPoints(meshVerticesInfo, markerTransform, this.transform, corners))
                {
                    Vector2Int posOnTexture = GetPointOnTextureByWorldCoordinates(item, this.transform, corners, resolutionX, resolutionY);
                    verticesOnTexture.Add(posOnTexture);                    
                }

                verticesOnTexture = OrderVertices(verticesOnTexture);

                return verticesOnTexture.ToArray();
            }

                                                                        private int GetVerticesOnTexture(MeshVertexInfo[] meshVerticesInfo, Transform markerTransform, ref Vector2Int[] result)
            {
                int c = GetContactPoints(meshVerticesInfo, markerTransform, this.transform, corners, ref contactPointsBuffer);
                
                if (c > result.Length)
                {
                    result = new Vector2Int[c];
                }

                int i;
                for (i = 0; i < c; i++)
                {
                    Vector2Int posOnTexture = GetPointOnTextureByWorldCoordinates(contactPointsBuffer[i], this.transform, corners, resolutionX, resolutionY);
                    result[i] = (posOnTexture);
                }

                return i;
            }

                                                                                                private void Draw(Vector3 position, float size, Color color, Vector3? lastPosition = null)
            {
                if (Mathf.Abs(color.r - backgroundColor.r) < 0.01f && 
                    Mathf.Abs(color.g - backgroundColor.g) < 0.01f && 
                    Mathf.Abs(color.b - backgroundColor.b) < 0.01f)
                {

                    return;
                }
                
                float pixelSize = Vector3.Distance(this.transform.TransformPoint(corners[1]), this.transform.TransformPoint(corners[0])) / resolutionX;

                if (!lastPosition.HasValue)
                {
                    Vector2Int pos1;

                    pos1 = GetPointOnTextureByWorldCoordinates(this.transform.TransformPoint(position), this.transform, corners, resolutionX, resolutionY);

                    DrawingBoardUtils.SetPixelsInRangeCS(renderTexture, pos1, (int)(size / pixelSize) + 1, color, computeShader);
                }
                else
                {
                    Vector2Int pos1, pos2;

                    pos1 = GetPointOnTextureByWorldCoordinates(this.transform.TransformPoint(position), this.transform, corners, resolutionX, resolutionY);
                    pos2 = GetPointOnTextureByWorldCoordinates(this.transform.TransformPoint(lastPosition.Value), this.transform, corners, resolutionX, resolutionY);

                    DrawingBoardUtils.SetPixelsInRangeOnLineCS(renderTexture, pos1, pos2, (int)(size / pixelSize) + 1, color, computeShader);
                }
            }

                                                                                    private void Draw(Vector2Int[] currentVertices, Color color, Vector2Int[] lastVertices = null)
            {
                verticesOnTexture.Clear();

                foreach (var item in currentVertices)
                {
                    verticesOnTexture.Add(item);
                }

                if (lastVertices == null)
                {
                    ConvexHull(ref verticesOnTexture);

                    SetPixelsInPolygonCS(renderTexture, verticesOnTexture, color, computeShader, ref cornersBuffer);
                }
                else
                {
                    foreach (var item in lastVertices)
                    {
                        verticesOnTexture.Add(item);
                    }

                    ConvexHull(ref verticesOnTexture);

                    SetPixelsInPolygonCS(renderTexture, verticesOnTexture, color, computeShader, ref cornersBuffer);
                }
            }

                                                                                                private void Draw(Vector2Int[] currentVertices, int count, Color color, Vector2Int[] lastVertices = null)
            {
                if (Mathf.Abs(color.r - backgroundColor.r) < 0.01f && 
                    Mathf.Abs(color.g - backgroundColor.g) < 0.01f && 
                    Mathf.Abs(color.b - backgroundColor.b) < 0.01f)
                {

                    return;
                }
                

                verticesOnTexture.Clear();

                for (int i = 0; i < count; i++)
                {
                    verticesOnTexture.Add(currentVertices[i]);
                }

                if (lastVertices == null)
                {
                    ConvexHull(ref verticesOnTexture);

                    SetPixelsInPolygonCS(renderTexture, verticesOnTexture, color, computeShader, ref cornersBuffer);
                }
                else
                {
                    foreach (var item in lastVertices)
                    {
                        verticesOnTexture.Add(item);
                    }

                    ConvexHull(ref verticesOnTexture);

                    SetPixelsInPolygonCS(renderTexture, verticesOnTexture, color, computeShader, ref cornersBuffer);
                }
            }           

            private void OnDrawGizmos()
            {
                if (!debug)
                {
                    return;
                }

                Gizmos.color = Color.red;

                for (int i = 0; i < corners.Length; i++)
                {
                    Gizmos.DrawWireSphere(this.transform.TransformPoint(corners[i]), 0.01f * i);
                }
            }

            private void OnDestroy()
            {
                renderTexture.Release();
                cornersBuffer.Release();
            }
            
                                                [ContextMenu("Fix Black Board - Set White Background")]
            public void FixBlackBoard()
            {
                backgroundColor = Color.white;

                if (drawObject != null)
                {
                    Renderer renderer = drawObject.GetComponent<Renderer>();
                    if (renderer != null && renderer.sharedMaterial != null)
                    {
                        Material mat = renderer.sharedMaterial;
                        if (mat.HasProperty("_BaseColor"))
                        {
                            mat.SetColor("_BaseColor", Color.white);

                        }
                    }
                }
                
                if (Application.isPlaying && renderTexture != null && computeShader != null)
                {
                    ClearBoard();

                }
                else if (!Application.isPlaying)
                {

                }
            }
        }

#if UNITY_EDITOR
        [CustomEditor(typeof(DrawingBoardTexture))]
        class DrawingBoardTextureEditor : Editor
        {
            public override void OnInspectorGUI()
            {
                var drawingBoardTexture = (DrawingBoardTexture)target;
                if (drawingBoardTexture == null) return;

                if (GUILayout.Button("Save Image"))
                {
                    drawingBoardTexture.SaveTextureToFile();
                }

                if (GUILayout.Button("Enable Drawing Switch"))
                {
                    bool isEnabled = drawingBoardTexture.IsDrawingEnabled();
                    drawingBoardTexture.EnableDrawing(!isEnabled);
                }

                if (GUILayout.Button("Clear Board"))
                {
                    drawingBoardTexture.ClearBoard();
                }

                if (GUILayout.Button("Set Image"))
                {
                    drawingBoardTexture.SetRenderTexture(drawingBoardTexture.GetSourceTexture(), true);
                }

                DrawDefaultInspector();
            }
        }
#endif
    }
}