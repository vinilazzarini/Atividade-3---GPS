using System.Collections.Generic;
using UnityEngine;
using TMPro;

[System.Serializable]
public class Alvo
{
    public string targetName;
    [Tooltip("Latitude em graus decimais (ex: -23.2134412)")]
    public double targetLatitude;
    [Tooltip("Longitude em graus decimais (ex: -46.8926803)")]
    public double targetLongitude;
    [HideInInspector] public GameObject spawnedMarker;
}

public class GPSARMarker : MonoBehaviour
{
    [Header("Coordenadas dos Alvos (Destinos)")]
    public List<Alvo> alvos = new List<Alvo>();
    [Header("Configurações do Prefab 3D")]
    public GameObject markerPrefab;
    [Header("Ajustes de Tamanho e Visibilidade")]
    [Tooltip("Tamanho base do objeto 3D em metros")]
    public float baseScale = 2.5f;
    [Tooltip("Aumenta a escala com a distância para manter o pino visível na rua")]
    public bool scaleWithDistance = true;
    [Tooltip("Só mostra o pino se o usuário estiver a até esta distância (metros)")]
    public float maxDistance = 50f;

    void Start()
    {
        // Inicia o serviço de GPS com alta precisão (1 metro de limiar)
        Input.location.Start(1f, 1f);
        // Ativa o sensor de bússola (magnetômetro)
        Input.compass.enabled = true;
    }

    void Update()
    {
        // Verifica se o serviço de localização do celular está ativo e rodando
        if (Input.location.status == LocationServiceStatus.Running)
        {
            float userLat = Input.location.lastData.latitude;
            float userLon = Input.location.lastData.longitude;
            // Repete o processo para cada prédio da lista
            foreach (Alvo alvo in alvos)
            {
                // Converte a diferença de coordenadas em metros (plano cartesiano)
                Vector3 rawOffset = CalculateOffset(userLat, userLon, (float)alvo.targetLatitude,
                                                    (float)alvo.targetLongitude);
                // Mostra o pino só se o prédio estiver a até 50 m
                if (alvo.spawnedMarker != null)
                    alvo.spawnedMarker.SetActive(rawOffset.magnitude <= maxDistance);
                // Rotaciona o vetor offset de acordo com a orientação da Bússola em relação ao True North
                float heading = Input.compass.trueHeading;
                Quaternion compassRotation = Quaternion.Euler(0, -heading, 0);
                Vector3 realWorldOffset = compassRotation * rawOffset;
                // Instancia o objeto 3D se ainda não existir na cena
                if (alvo.spawnedMarker == null && markerPrefab != null)
                {
                    alvo.spawnedMarker = Instantiate(markerPrefab, transform.position + realWorldOffset,
                                                Quaternion.identity);
                    // Escreve o nome do prédio no texto acima do pino
                    TMP_Text label = alvo.spawnedMarker.GetComponentInChildren<TMP_Text>();
                    if (label != null) label.text = alvo.targetName;
                }
                else if (alvo.spawnedMarker != null)
                {
                    // Atualiza a posição relativa no mundo 3D
                    alvo.spawnedMarker.transform.position = transform.position + realWorldOffset;
                    // Efeito Billboarding: Faz o objeto virar sempre de frente para a câmera
                    alvo.spawnedMarker.transform.LookAt(new Vector3(transform.position.x,
                                                   alvo.spawnedMarker.transform.position.y,
                                                   transform.position.z));
                    // Aplica escala dinâmica para manter visibilidade em longas distâncias
                    if (scaleWithDistance)
                    {
                        float distance = Vector3.Distance(transform.position,
                                                          alvo.spawnedMarker.transform.position);
                        float currentScale = Mathf.Max(baseScale, distance * 0.15f);
                        alvo.spawnedMarker.transform.localScale = Vector3.one * currentScale;
                    }
                    else
                    {
                        alvo.spawnedMarker.transform.localScale = Vector3.one * baseScale;
                    }
                }
            }
        }
    }

    // Converte a diferença de Latitude e Longitude para metros nos eixos X (L/O) e Z (N/S).
    private Vector3 CalculateOffset(float userLat, float userLon, float targetLat, float targetLon)
    {
        float metersPerDegreeLat = 111000f; // Aproximadamente 111 km por grau de latitude
        float metersPerDegreeLon = 111000f * Mathf.Cos(userLat * Mathf.Deg2Rad);
        float offsetZ = (targetLat - userLat) * metersPerDegreeLat; // Eixo Norte / Sul
        float offsetX = (targetLon - userLon) * metersPerDegreeLon; // Eixo Leste / Oeste
        return new Vector3(offsetX, 0f, offsetZ);
    }
}