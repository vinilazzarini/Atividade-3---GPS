using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using Google.XR.ARCoreExtensions;
using TMPro;

[System.Serializable]
public class AlvoGeo
{
    public string targetName;
    [Tooltip("Latitude em graus decimais (ex: -23.2134412)")]
    public double targetLatitude;
    [Tooltip("Longitude em graus decimais (ex: -46.8926803)")]
    public double targetLongitude;
    [HideInInspector] public GameObject spawnedMarker;
}

public class GeospatialMarker : MonoBehaviour
{
    [Header("Coordenadas dos Alvos (Destinos)")]
    public List<AlvoGeo> alvos = new List<AlvoGeo>();
    [Header("Configurações do Prefab 3D")]
    public GameObject markerPrefab;
    [Header("Componentes AR (arraste do XR Origin)")]
    public AREarthManager earthManager;
    public ARAnchorManager anchorManager;
    [Header("Ajustes")]
    public float baseScale = 1f;
    [Tooltip("Só mostra o pin se o usuário estiver a até esta distância (metros)")]
    public float maxDistance = 50f;
    [Tooltip("Altura do pin acima do celular (metros)")]
    public float alturaPin = 2f;
    [Tooltip("Precisão mínima (m) antes de criar os pins")]
    public float precisaoMinima = 10f;

    private bool criado = false;
    private string status = "";

    void Update()
    {
        // Espera o Geospatial ficar pronto e rastreando
        if (earthManager.EarthState != EarthState.Enabled)
        {
            status = "Earth: " + earthManager.EarthState;
            return;
        }
        if (earthManager.EarthTrackingState != TrackingState.Tracking)
        {
            status = "Localizando... aponte para prédios e ruas";
            return;
        }

        GeospatialPose pose = earthManager.CameraGeospatialPose;
        status = "Precisão: " + pose.HorizontalAccuracy.ToString("0.0") + " m";

        // Cria as âncoras uma vez, quando a precisão estiver boa
        if (!criado && pose.HorizontalAccuracy <= precisaoMinima)
        {
            foreach (AlvoGeo alvo in alvos)
            {
                ARGeospatialAnchor anchor = anchorManager.AddAnchor(
                    alvo.targetLatitude, alvo.targetLongitude,
                    pose.Altitude + alturaPin, Quaternion.identity);
                if (anchor == null) continue;

                alvo.spawnedMarker = Instantiate(markerPrefab, anchor.transform);
                alvo.spawnedMarker.transform.localScale = Vector3.one * baseScale;
                TMP_Text label = alvo.spawnedMarker.GetComponentInChildren<TMP_Text>();
                if (label != null) label.text = alvo.targetName;
            }
            criado = true;
        }

        // Mostra só os prédios a até 50 m e vira o pin para a câmera
        Vector3 cam = Camera.main.transform.position;
        foreach (AlvoGeo alvo in alvos)
        {
            if (alvo.spawnedMarker == null) continue;
            float distance = CalculateOffset((float)pose.Latitude, (float)pose.Longitude,
                                             (float)alvo.targetLatitude, (float)alvo.targetLongitude).magnitude;
            alvo.spawnedMarker.SetActive(distance <= maxDistance);

            Vector3 p = alvo.spawnedMarker.transform.position;
            alvo.spawnedMarker.transform.LookAt(new Vector3(cam.x, p.y, cam.z));
        }
    }

    // Mesma conversão da aula: diferença de Latitude/Longitude em metros
    private Vector3 CalculateOffset(float userLat, float userLon, float targetLat, float targetLon)
    {
        float metersPerDegreeLat = 111000f;
        float metersPerDegreeLon = 111000f * Mathf.Cos(userLat * Mathf.Deg2Rad);
        float offsetZ = (targetLat - userLat) * metersPerDegreeLat;
        float offsetX = (targetLon - userLon) * metersPerDegreeLon;
        return new Vector3(offsetX, 0f, offsetZ);
    }

    void OnGUI()
    {
        GUI.skin.label.fontSize = 36;
        GUI.Label(new Rect(30, 30, Screen.width - 60, 200), status);
    }
}
