using System;
using System.IO;
using System.Reflection;
using BepInEx;
using BepInEx.Unity.IL2CPP;
using Il2CppInterop.Runtime.Attributes;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SunDash;

[BepInPlugin("com.dash.sundash", "SunDash", "1.0.0")]
[BepInProcess("Among Us.exe")]
public class SunDashPlugin : BasePlugin
{
    public override void Load()
    {
        AddComponent<SunDashUI>();
        Log.LogInfo("SunDash carregado!");
    }
}

public class SunDashUI : MonoBehaviour
{
    const float Duracao = 2f;          // segundos das mensagens
    const float TamanhoMarca = 0.11f;  // altura da marca d'agua (fracao da tela)

    Texture2D logo;
    AudioSource audioSource;
    AudioClip som;
    string cenaAnterior = "";
    bool jaMostrouBoasVindas;
    float tempoBoasVindas, tempoFinal;

    public SunDashUI(IntPtr ptr) : base(ptr) { }

    void Awake()
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("logo.png");
        using var ms = new MemoryStream();
        stream.CopyTo(ms);
        logo = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        ImageConversion.LoadImage(logo, ms.ToArray());
        logo.hideFlags = HideFlags.HideAndDontSave;
    }

    void Update()
    {
        string cena = SceneManager.GetActiveScene().name;
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f); // travadas de load nao comem o tempo

        if (tempoBoasVindas > 0) tempoBoasVindas -= dt;
        if (tempoFinal > 0) tempoFinal -= dt;

        if (cena == cenaAnterior) return;
        cenaAnterior = cena;

        if (cena == "MainMenu" && !jaMostrouBoasVindas)
        {
            jaMostrouBoasVindas = true;
            tempoBoasVindas = Duracao;
        }

        if (cena == "EndGame")
        {
            tempoFinal = Duracao;
            TocarSom();
        }
        else tempoFinal = 0;
    }

    void OnGUI()
    {
        if (logo == null) return;
        GUI.depth = -1000;
        float sw = Screen.width, sh = Screen.height;

        // Marca d'agua: so na partida (nunca na lobby)
        if (ShipStatus.Instance != null && LobbyBehaviour.Instance == null)
        {
            float h = sh * TamanhoMarca;
            float w = h * logo.width / logo.height;
            GUI.DrawTexture(new Rect(sw - w - 8, sh - h - 8, w, h), logo);
        }

        if (tempoBoasVindas > 0)
        {
            GUI.color = new Color(1, 1, 1, Fade(tempoBoasVindas));
            float h = sh * 0.35f;
            float w = h * logo.width / logo.height;
            GUI.DrawTexture(new Rect((sw - w) / 2, sh * 0.2f, w, h), logo);
            Texto("Obrigado por usar o SunDash", sh * 0.62f, sh * 0.06f);
        }

        if (tempoFinal > 0)
        {
            GUI.color = new Color(1, 1, 1, Fade(tempoFinal));
            Texto("Feito por Dash", sh * 0.45f, sh * 0.09f);
        }

        GUI.color = Color.white;
    }

    // Aparece e some suavemente
    [HideFromIl2Cpp]
    static float Fade(float resta) =>
        Mathf.Clamp01(Mathf.Min(resta, Duracao - resta) / 0.3f);

    [HideFromIl2Cpp]
    static void Texto(string texto, float y, float tamanho)
    {
        var estilo = new GUIStyle(GUI.skin.label)
        {
            fontSize = (int)tamanho,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };
        var area = new Rect(0, y, Screen.width, tamanho * 1.6f);

        estilo.normal.textColor = Color.black; // sombra
        GUI.Label(new Rect(area.x + 3, area.y + 3, area.width, area.height), texto, estilo);
        estilo.normal.textColor = new Color(1f, 0.85f, 0.4f);
        GUI.Label(area, texto, estilo);
    }

    // Efeito sonoro gerado no codigo (4 notas subindo), sem arquivo de audio
    [HideFromIl2Cpp]
    void TocarSom()
    {
        try
        {
            if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
            if (som == null)
            {
                const int taxa = 44100;
                float[] notas = { 523.25f, 659.25f, 783.99f, 1046.5f };
                int porNota = taxa / 8;
                var dados = new float[porNota * 3 + taxa / 2];

                for (int n = 0; n < notas.Length; n++)
                    for (int i = 0; i < taxa / 2 && n * porNota + i < dados.Length; i++)
                    {
                        float t = i / (float)taxa;
                        float volume = Mathf.Min(1f, t * 100f) * Mathf.Exp(-t * 7f);
                        dados[n * porNota + i] += Mathf.Sin(2f * Mathf.PI * notas[n] * t) * volume * 0.25f;
                    }

                som = AudioClip.Create("SunDashSom", dados.Length, 1, taxa, false);
                som.SetData(dados, 0);
                som.hideFlags = HideFlags.HideAndDontSave;
            }
            audioSource.PlayOneShot(som);
        }
        catch (Exception e)
        {
            Debug.LogWarning("SunDash: falha no som: " + e.Message);
        }
    }
}
