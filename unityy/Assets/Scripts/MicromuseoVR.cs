using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public class MicromuseoVR : MonoBehaviour
{
    [Header("Modelos importados (arrastra aquí tus GLB)")]
    public GameObject modeloCohete;
    public GameObject modeloPlaneta;
    public GameObject modeloSol;

    const int TOTAL = 3;
    const float RADIO = 2.8f;
    const string BIENVENIDA = "Bienvenido al Micromuseo del Cielo\n\nEmpieza con el cohete que tienes enfrente. Luego gira para encontrar el planeta y, después, el Sol. Apunta con el control y presiona el gatillo sobre cada uno. Los botones de abajo silencian el sonido o reinician el recorrido.";
    const string CIERRE = "¡Recorrido completo!\n\nExploraste el cohete, Saturno y el Sol. El universo es enorme y apenas empezamos a conocerlo.\n\nPulsa Reiniciar para volver a empezar.";

    class Item
    {
        public string titulo, texto;
        public float angulo, freq;
        public Color color;
        public GameObject modelo;
        public Transform raiz;
        public GameObject aro;
        public AudioSource fuente;
        public AudioClip chime;
        public Material[] mats;
        public Color[] orig;
        public bool visitado;
        public Coroutine pulso;
    }

    List<Item> items = new List<Item>();
    Dictionary<XRSimpleInteractable, System.Action> acciones = new Dictionary<XRSimpleInteractable, System.Action>();
    XRSimpleInteractable[] hov = new XRSimpleInteractable[2];
    bool[] prev = new bool[2];
    Transform hud;
    Text txtPanel, txtSonido;
    AudioSource sFanfare;
    AudioClip clipFanfare;
    Coroutine cierre;
    bool silenciado;
    Font fuenteUI;

    void Start()
    {
        if (FindFirstObjectByType<XRInteractionManager>() == null)
            new GameObject("XR Interaction Manager").AddComponent<XRInteractionManager>();

        fuenteUI = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        var cam = Camera.main;
        if (cam != null) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.02f, 0.04f, 0.12f); }

        // Piso
        var piso = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        DestroyImmediate(piso.GetComponent<Collider>());
        piso.transform.localScale = new Vector3(8f, 0.01f, 8f);
        piso.GetComponent<Renderer>().material.color = new Color(0.1f, 0.14f, 0.28f);

        // Panel y botones (se giran hacia el objeto seleccionado)
        hud = new GameObject("HUD").transform;
        txtPanel = CrearPanel(hud, new Vector3(0, 2.6f, 2.4f), new Vector2(1600, 800), new Color(0.04f, 0.07f, 0.19f, 0.92f), 52, null);
        txtPanel.text = BIENVENIDA;
        txtSonido = CrearPanel(hud, new Vector3(-0.65f, 1f, 1.6f), new Vector2(500, 140), new Color(0.14f, 0.23f, 0.48f), 44, AlternarSonido);
        txtSonido.text = "Sonido: activado";
        CrearPanel(hud, new Vector3(0.65f, 1f, 1.6f), new Vector2(500, 140), new Color(0.48f, 0.14f, 0.25f), 44, Reiniciar).text = "Reiniciar";

        // Audio ambiente (no espacial) y fanfarria
        var amb = gameObject.AddComponent<AudioSource>();
        amb.clip = Pad(); amb.loop = true; amb.volume = 0.15f; amb.spatialBlend = 0f; amb.Play();
        sFanfare = gameObject.AddComponent<AudioSource>();
        sFanfare.spatialBlend = 0f; sFanfare.volume = 0.6f;
        clipFanfare = Fanfare();

        // Objetos en círculo
        items.Add(new Item { titulo = "El cohete", texto = "Avanza expulsando gases hacia atrás, por la tercera ley de Newton. Para escapar de la gravedad terrestre necesita alcanzar unos 11.2 km/s.", angulo = 0, freq = 659, color = new Color(0.92f, 0.94f, 0.98f), modelo = modeloCohete });
        items.Add(new Item { titulo = "Saturno", texto = "Es el segundo planeta más grande. Sus anillos son de hielo y roca, y miden cientos de miles de kilómetros de ancho con un grosor de apenas decenas de metros.", angulo = 120, freq = 523, color = new Color(0.85f, 0.72f, 0.48f), modelo = modeloPlaneta });
        items.Add(new Item { titulo = "El Sol", texto = "Es una estrella que concentra cerca del 99.8 % de la masa del Sistema Solar. Su superficie ronda los 5,500 °C y su luz tarda unos 8 minutos en llegar a la Tierra.", angulo = 240, freq = 392, color = new Color(1f, 0.7f, 0f), modelo = modeloSol });
        foreach (var it in items) ConstruirItem(it);

        // Zumbido espacial que sale del Sol
        var hum = items[2].raiz.gameObject.AddComponent<AudioSource>();
        hum.clip = Zumbido(); hum.loop = true; hum.volume = 0.1f;
        hum.spatialBlend = 1f; hum.minDistance = 1f; hum.maxDistance = 15f; hum.Play();
    }

    // ---------- Construcción ----------
    void ConstruirItem(Item it)
    {
        float a = it.angulo * Mathf.Deg2Rad;
        var raiz = new GameObject(it.titulo).transform;
        raiz.position = new Vector3(RADIO * Mathf.Sin(a), 1.4f, RADIO * Mathf.Cos(a));
        raiz.rotation = Quaternion.LookRotation(new Vector3(-raiz.position.x, 0, -raiz.position.z));
        it.raiz = raiz;

        if (it.modelo != null)
        {
            var m = Instantiate(it.modelo, raiz);
            m.transform.localPosition = Vector3.zero;
            m.transform.localRotation = Quaternion.identity;
            Ajustar(m, raiz.position, 1.2f);
        }
        else Primitivos(it, raiz);

        // Colores originales (para el cambio visual y el reinicio)
        var rends = raiz.GetComponentsInChildren<Renderer>();
        var lm = new List<Material>();
        foreach (var r in rends) lm.AddRange(r.materials);
        it.mats = lm.ToArray();
        it.orig = new Color[it.mats.Length];
        for (int i = 0; i < it.mats.Length; i++)
        {
            var p = Prop(it.mats[i]);
            it.orig[i] = p != null ? it.mats[i].GetColor(p) : Color.white;
        }

        // Aro que aparece al visitar el objeto
        var aro = new GameObject("Aro");
        aro.transform.SetParent(raiz, false);
        var lr = aro.AddComponent<LineRenderer>();
        lr.useWorldSpace = false; lr.loop = true; lr.positionCount = 48; lr.widthMultiplier = 0.02f;
        lr.material = new Material(Shader.Find("Sprites/Default"));
        lr.startColor = lr.endColor = new Color(0.3f, 0.82f, 0.88f);
        for (int i = 0; i < 48; i++)
        {
            float t = i / 48f * Mathf.PI * 2f;
            lr.SetPosition(i, new Vector3(Mathf.Cos(t) * 0.8f, Mathf.Sin(t) * 0.8f, 0));
        }
        aro.SetActive(false);
        it.aro = aro;

        // Sonido espacial de interacción
        it.fuente = raiz.gameObject.AddComponent<AudioSource>();
        it.fuente.spatialBlend = 1f; it.fuente.minDistance = 1f; it.fuente.maxDistance = 15f; it.fuente.playOnAwake = false;
        it.chime = Tono(it.freq, 1.6f);

        // Seleccionable con el rayo del control
        var sc = raiz.gameObject.AddComponent<SphereCollider>();
        sc.radius = 0.7f;
        Seleccionable(raiz.gameObject, () => Seleccionar(it));
    }

    void Primitivos(Item it, Transform raiz)
    {
        if (it.titulo == "El cohete")
        {
            P(PrimitiveType.Capsule, raiz, Vector3.zero, new Vector3(0.4f, 0.55f, 0.4f), it.color);
            P(PrimitiveType.Sphere, raiz, new Vector3(0, 0.55f, 0), new Vector3(0.4f, 0.4f, 0.4f), new Color(0.85f, 0.2f, 0.2f));
        }
        else if (it.titulo == "Saturno")
        {
            P(PrimitiveType.Sphere, raiz, Vector3.zero, Vector3.one * 0.7f, it.color);
            var anillo = P(PrimitiveType.Cylinder, raiz, Vector3.zero, new Vector3(1.5f, 0.01f, 1.5f), new Color(0.75f, 0.64f, 0.46f));
            anillo.transform.localRotation = Quaternion.Euler(20, 0, 0);
        }
        else P(PrimitiveType.Sphere, raiz, Vector3.zero, Vector3.one * 0.9f, it.color);
    }

    GameObject P(PrimitiveType tipo, Transform padre, Vector3 pos, Vector3 esc, Color c)
    {
        var g = GameObject.CreatePrimitive(tipo);
        DestroyImmediate(g.GetComponent<Collider>());
        g.transform.SetParent(padre, false);
        g.transform.localPosition = pos; g.transform.localScale = esc;
        g.GetComponent<Renderer>().material.color = c;
        return g;
    }

    // Escala y centra un modelo importado, sin importar su tamaño original
    void Ajustar(GameObject go, Vector3 centro, float tam)
    {
        var rs = go.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return;
        Bounds b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        go.transform.localScale *= tam / Mathf.Max(b.size.x, b.size.y, b.size.z);
        b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        go.transform.position += centro - b.center;
    }

    Text CrearPanel(Transform padre, Vector3 pos, Vector2 tam, Color fondo, int fs, System.Action accion)
    {
        var go = new GameObject("Panel");
        go.transform.SetParent(padre, false);
        go.AddComponent<Canvas>().renderMode = RenderMode.WorldSpace;
        var rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = tam; rt.localScale = Vector3.one * 0.002f; rt.localPosition = pos;
        go.AddComponent<Image>().color = fondo;
        var tg = new GameObject("Texto");
        tg.transform.SetParent(go.transform, false);
        var t = tg.AddComponent<Text>();
        t.font = fuenteUI; t.fontSize = fs; t.alignment = TextAnchor.MiddleCenter; t.color = Color.white;
        var r = t.rectTransform;
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
        r.offsetMin = new Vector2(20, 20); r.offsetMax = new Vector2(-20, -20);
        if (accion != null)
        {
            var bc = go.AddComponent<BoxCollider>();
            bc.size = new Vector3(tam.x, tam.y, 40);
            Seleccionable(go, accion);
        }
        return t;
    }

    // ---------- Interacción ----------
    void Seleccionable(GameObject go, System.Action accion)
    {
        var xi = go.AddComponent<XRSimpleInteractable>();
        acciones[xi] = accion;
        xi.hoverEntered.AddListener(a => { int h = Mano(a.interactorObject.handedness.ToString()); if (h >= 0) hov[h] = xi; });
        xi.hoverExited.AddListener(a => { int h = Mano(a.interactorObject.handedness.ToString()); if (h >= 0 && hov[h] == xi) hov[h] = null; });
    }

    int Mano(string s) { return s.Contains("Left") ? 0 : (s.Contains("Right") ? 1 : -1); }

    void Update()
    {
        Gatillo(0, XRNode.LeftHand);
        Gatillo(1, XRNode.RightHand);
    }

    // Seleccionar = apuntar (hover del rayo) + presionar el gatillo
    void Gatillo(int i, XRNode nodo)
    {
        bool p = false;
        InputDevices.GetDeviceAtXRNode(nodo).TryGetFeatureValue(CommonUsages.triggerButton, out p);
        if (p && !prev[i] && hov[i] != null && acciones.TryGetValue(hov[i], out var ac)) ac();
        prev[i] = p;
    }

    void Seleccionar(Item it)
    {
        bool primero = !it.visitado;
        it.visitado = true;
        it.fuente.PlayOneShot(it.chime);
        if (it.pulso != null) StopCoroutine(it.pulso);
        it.pulso = StartCoroutine(Pulso(it.raiz));
        it.aro.SetActive(true);
        Tinte(it, true);
        hud.rotation = Quaternion.Euler(0, it.angulo, 0);
        txtPanel.text = it.titulo + "\n\n" + it.texto + "\n\nObjetos explorados: " + Visitados() + " de " + TOTAL;
        if (primero && Visitados() == TOTAL) cierre = StartCoroutine(Cierre());
    }

    int Visitados() { int n = 0; foreach (var it in items) if (it.visitado) n++; return n; }

    IEnumerator Pulso(Transform t)
    {
        float d = 0.5f;
        for (float x = 0; x < d; x += Time.deltaTime)
        {
            t.localScale = Vector3.one * (1f + 0.25f * Mathf.Sin(x / d * Mathf.PI));
            yield return null;
        }
        t.localScale = Vector3.one;
    }

    IEnumerator Cierre()
    {
        yield return new WaitForSeconds(2.5f);
        txtPanel.text = CIERRE;
        sFanfare.PlayOneShot(clipFanfare);
    }

    void Reiniciar()
    {
        if (cierre != null) StopCoroutine(cierre);
        foreach (var it in items) { it.visitado = false; it.aro.SetActive(false); Tinte(it, false); }
        hud.rotation = Quaternion.identity;
        txtPanel.text = BIENVENIDA;
    }

    void AlternarSonido()
    {
        silenciado = !silenciado;
        AudioListener.volume = silenciado ? 0f : 1f;
        txtSonido.text = silenciado ? "Sonido: silenciado" : "Sonido: activado";
    }

    string Prop(Material m) { return m.HasProperty("_BaseColor") ? "_BaseColor" : (m.HasProperty("_Color") ? "_Color" : null); }

    void Tinte(Item it, bool on)
    {
        for (int i = 0; i < it.mats.Length; i++)
        {
            var p = Prop(it.mats[i]);
            if (p == null) continue;
            it.mats[i].SetColor(p, on ? Color.Lerp(it.orig[i], new Color(0.3f, 0.85f, 0.9f), 0.45f) : it.orig[i]);
        }
    }

    // ---------- Sonidos generados por código ----------
    AudioClip Tono(float f, float dur)
    {
        int n = (int)(44100 * dur);
        var d = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = i / 44100f;
            float env = Mathf.Exp(-3f * t / dur) * Mathf.Min(1f, t / 0.01f);
            d[i] = (Mathf.Sin(2 * Mathf.PI * f * t) * 0.8f + Mathf.Sin(4 * Mathf.PI * f * t) * 0.2f) * env * 0.5f;
        }
        var c = AudioClip.Create("tono", n, 1, 44100, false);
        c.SetData(d, 0);
        return c;
    }

    AudioClip Pad()
    {
        int n = 44100 * 4;
        var d = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = i / 44100f;
            d[i] = (Mathf.Sin(2 * Mathf.PI * 55f * t) + Mathf.Sin(2 * Mathf.PI * 82.5f * t)) * 0.25f;
        }
        var c = AudioClip.Create("pad", n, 1, 44100, false);
        c.SetData(d, 0);
        return c;
    }

    AudioClip Zumbido()
    {
        int n = 44100;
        var d = new float[n];
        for (int i = 0; i < n; i++) d[i] = Mathf.Sin(2 * Mathf.PI * 220f * i / 44100f) * 0.5f;
        var c = AudioClip.Create("zumbido", n, 1, 44100, false);
        c.SetData(d, 0);
        return c;
    }

    AudioClip Fanfare()
    {
        float[] notas = { 523f, 659f, 784f, 1047f };
        int n = (int)(44100 * (0.54f + 0.9f));
        var d = new float[n];
        for (int k = 0; k < notas.Length; k++)
            for (int i = 0; i < n; i++)
            {
                float t = i / 44100f - k * 0.18f;
                if (t < 0 || t > 0.9f) continue;
                d[i] += Mathf.Sin(2 * Mathf.PI * notas[k] * t) * Mathf.Exp(-4f * t) * Mathf.Min(1f, t / 0.02f) * 0.25f;
            }
        var c = AudioClip.Create("fanfare", n, 1, 44100, false);
        c.SetData(d, 0);
        return c;
    }
}