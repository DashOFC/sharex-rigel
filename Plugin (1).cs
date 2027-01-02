using System;
using System.IO;
using System.Reflection;
using BepInEx;
using BepInEx.Unity.IL2CPP;
using Il2CppInterop.Runtime.Attributes;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SunDash;

[BepInPlugin("com.dash.sundash", "SunDash", "1.1.0")]
public class SunDashPlugin : BasePlugin
{
    public override void Load()
    {
        Log.LogInfo("SunDash carregado!");
        AddComponent<SunDashUI>();
    }
}

public class SunDashUI : MonoBehaviour
{
    const float Duracao = 2f;          // segundos das mensagens
    const float TamanhoMarca = 0.11f;  // altura da marca d'agua (fracao da tela)

    Sprite logo;
    AudioSource audioSource;
    AudioClip som;
    GameObject raiz;
    SpriteRenderer marca, logoCentro;
    TextMeshPro textoCentro;
    string cenaAnterior = "", ultimoErro = "";
    bool jaMostrouBoasVindas;
    float tempoBoasVindas, tempoFinal;

    public SunDashUI(IntPtr ptr) : base(ptr) { }

    void Awake()
    {
        Avisar("interface iniciada");
        try
        {
            using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("logo.png");
            using var ms = new MemoryStream();
            stream.CopyTo(ms);
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            ImageConversion.LoadImage(tex, ms.ToArray());
            tex.hideFlags = HideFlags.HideAndDontSave;
            logo = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            logo.hideFlags = HideFlags.HideAndDontSave;
            Avisar("logo carregado");
        }
        catch (Exception e) { Avisar("ERRO no logo: " + e); }
    }

    void LateUpdate()
    {
        try { Atualizar(); }
        catch (Exception e)
        {
            if (e.Message == ultimoErro) return; // nao repete o mesmo erro
            ultimoErro = e.Message;
            Avisar("ERRO: " + e);
        }
    }

    [HideFromIl2Cpp]
    void Atualizar()
    {
        string cena = SceneManager.GetActiveScene().name;
        if (cena != cenaAnterior)
        {
            cenaAnterior = cena;
            Avisar("cena: " + cena);
            if (cena == "MainMenu" && !jaMostrouBoasVindas)
            {
                jaMostrouBoasVindas = true;
                tempoBoasVindas = Duracao;
            }
            tempoFinal = 0;
            if (cena == "EndGame")
            {
                tempoFinal = Duracao;
                TocarSom();
            }
        }

        var cam = Camera.main;
        if (cam == null) return;
        if (raiz == null) Montar();
        if (raiz.transform.parent != cam.transform) raiz.transform.SetParent(cam.transform, false);
        raiz.transform.localPosition = new Vector3(0, 0, cam.nearClipPlane + 0.5f);

        float alto = cam.orthographicSize * 2f, largo = alto * cam.aspect;

        // Marca d'agua: so na partida (nunca na lobby)
        marca.enabled = logo != null && ShipStatus.Instance != null && LobbyBehaviour.Instance == null;
        if (marca.enabled)
        {
            float h = alto * TamanhoMarca;
            float w = h * logo.rect.width / logo.rect.height;
            Posicionar(marca, h, new Vector3(largo / 2 - w / 2 - 0.05f, -alto / 2 + h / 2 + 0.05f, 0));
        }

        bool boas = tempoBoasVindas > 0, fim = tempoFinal > 0;
        logoCentro.enabled = boas && logo != null;
        textoCentro.gameObject.SetActive(boas || fim);

        if (boas || fim)
        {
            if (textoCentro.font == null)
            {
                var outro = UnityEngine.Object.FindObjectOfType<TextMeshPro>();
                if (outro != null) textoCentro.font = outro.font;
            }
            float resta = boas ? tempoBoasVindas : tempoFinal;
            float alfa = Fade(resta);
            textoCentro.text = boas ? "Obrigado por usar o SunDash" : "Feito por Dash";
            textoCentro.fontSize = alto * (boas ? 0.6f : 0.9f);
            textoCentro.color = new Color(1f, 0.85f, 0.4f, alfa);
            textoCentro.rectTransform.sizeDelta = new Vector2(largo, alto * 0.2f);
            textoCentro.transform.localPosition = new Vector3(0, boas ? -alto * 0.18f : 0, 0);

            if (logoCentro.enabled)
            {
                logoCentro.color = new Color(1, 1, 1, alfa);
                Posicionar(logoCentro, alto * 0.35f, new Vector3(0, alto * 0.12f, 0));
            }

            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            if (boas) tempoBoasVindas -= dt;
            if (fim) tempoFinal -= dt;
        }
    }

    [HideFromIl2Cpp]
    void Montar()
    {
        raiz = new GameObject("SunDash");
        raiz.layer = 5;
        marca = CriarImagem("Marca");
        logoCentro = CriarImagem("LogoCentro");

        var go = new GameObject("Texto");
        go.layer = 5;
        go.transform.SetParent(raiz.transform, false);
        textoCentro = go.AddComponent<TextMeshPro>();
        textoCentro.alignment = TextAlignmentOptions.Center;
        textoCentro.fontStyle = FontStyles.Bold;
        textoCentro.enableWordWrapping = false;
        textoCentro.sortingOrder = 32000;
    }

    [HideFromIl2Cpp]
    SpriteRenderer CriarImagem(string nome)
    {
        var go = new GameObject(nome);
        go.layer = 5;
        go.transform.SetParent(raiz.transform, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = logo;
        sr.sortingOrder = 32000;
        sr.enabled = false;
        return sr;
    }

    [HideFromIl2Cpp]
    void Posicionar(SpriteRenderer sr, float altura, Vector3 pos)
    {
        float escala = altura / (logo.rect.height / 100f);
        sr.transform.localScale = new Vector3(escala, escala, 1);
        sr.transform.localPosition = pos;
    }

    [HideFromIl2Cpp]
    static void Avisar(string msg) => Debug.Log("[SunDash] " + msg);

    // Aparece e some suavemente
    [HideFromIl2Cpp]
    static float Fade(float resta) =>
        Mathf.Clamp01(Mathf.Min(resta, Duracao - resta) / 0.3f);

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
