using System.Collections;
using System.Collections.Generic;
using RayFire;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Da mettere sul GameObject "Runtime" (figlio di "MeshDemolitionTypes").
///
/// - DestroyButton: demolisce i RayfireRigid figli che sono ancora interi.
/// - RepairButton : ricompone quelli demolti (i pezzi tornano al loro posto, poi l'oggetto
///                  originale viene ripristinato allo stato iniziale).
///
/// La demolizione da collisione viene disattivata: l'unico modo per demolire e' il pulsante.
/// </summary>
// Ordine negativo: l'Awake di questo script parte PRIMA di quello dei RayfireRigid,
// cosi' le impostazioni modificate qui vengono lette correttamente da RayFire.
[DefaultExecutionOrder(-1000)]
public class RuntimeDemolitionController : MonoBehaviour
{
    [Header("Pulsanti UI")]
    [SerializeField] private Button destroyButton;
    [SerializeField] private Button repairButton;

    [Header("Demolizione")]
    [Tooltip("Spegne 'Collision' nei RayfireRigid: niente piu' demolizione da urto.")]
    [SerializeField] private bool disableCollisionDemolition = true;

    [Header("Riparazione")]
    [Tooltip("Durata della transizione in secondi. 0 = ripristino istantaneo.")]
    [SerializeField, Min(0f)] private float repairDuration = 1f;
    [SerializeField] private AnimationCurve repairCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    private class RigidEntry
    {
        public RayfireRigid rigid;
        public DemolitionType originalDemolitionType;

        // Snapshot scattato subito dopo la demolizione: posa di ogni frammento
        // relativa all'oggetto originale ancora intero.
        public List<RayfireRigid> fragments;
        public Matrix4x4[] fragmentsRelativeToOriginal;

        public bool IsDemolished => rigid != null && rigid.limitations.demolished;
    }

    private readonly List<RigidEntry> entries = new List<RigidEntry>();
    private bool isRepairing;

    public bool IsRepairing => isRepairing;

    // ---------------------------------------------------------------- Setup

    private void Awake()
    {
        // true = include anche i figli disattivi (es. "Rock")
        foreach (RayfireRigid rigid in GetComponentsInChildren<RayfireRigid>(true))
        {
            // Gli oggetti senza demolizione (i "Kinematik") fanno solo da supporto
            if (rigid.demolitionType == DemolitionType.None)
                continue;

            // Indispensabile: con DestroyWithDelay l'originale verrebbe distrutto per sempre
            // dopo la demolizione e non si potrebbe piu' riparare.
            rigid.reset.action = RFReset.PostDemolitionType.DeactivateToReset;

            if (disableCollisionDemolition)
                rigid.limitations.col = false;

            entries.Add(new RigidEntry { rigid = rigid, originalDemolitionType = rigid.demolitionType });
        }
    }

    private void OnEnable()
    {
        if (destroyButton != null) destroyButton.onClick.AddListener(DestroyRuntime);
        if (repairButton != null) repairButton.onClick.AddListener(RepairRuntime);
    }

    private void OnDisable()
    {
        if (destroyButton != null) destroyButton.onClick.RemoveListener(DestroyRuntime);
        if (repairButton != null) repairButton.onClick.RemoveListener(RepairRuntime);
    }

    // Chiamato dall'editor quando aggiungi il componente: cerca i pulsanti per nome.
    private void Reset()
    {
        foreach (Button b in FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (b.name == "DestroyButton") destroyButton = b;
            else if (b.name == "RepairButton") repairButton = b;
        }
    }

    // ------------------------------------------------------------- Demolizione

    public void DestroyRuntime()
    {
        // Durante la riparazione gli oggetti non sono ancora interi
        if (isRepairing)
            return;

        foreach (RigidEntry e in entries)
        {
            if (e.rigid == null) continue;
            if (!e.rigid.gameObject.activeInHierarchy) continue; // es. Rock disattivato
            if (e.rigid.limitations.demolished) continue;        // gia' demolito

            e.rigid.demolitionType = e.originalDemolitionType;
            e.rigid.Demolish();

            // Salvo dove si trova ogni frammento rispetto all'originale (serve per la transizione)
            e.fragments = null;
            e.fragmentsRelativeToOriginal = null;
            if (e.rigid.limitations.demolished && e.rigid.HasFragments)
            {
                Matrix4x4 worldToLocal = e.rigid.transform.worldToLocalMatrix;
                e.fragments = new List<RayfireRigid>(e.rigid.fragments);
                e.fragmentsRelativeToOriginal = new Matrix4x4[e.fragments.Count];
                for (int i = 0; i < e.fragments.Count; i++)
                {
                    if (e.fragments[i] != null)
                        e.fragmentsRelativeToOriginal[i] = worldToLocal * e.fragments[i].transform.localToWorldMatrix;
                }
            }
        }
    }

    // ------------------------------------------------------------ Riparazione

    public void RepairRuntime()
    {
        if (isRepairing)
            return;

        List<RigidEntry> toRepair = entries.FindAll(e => e.IsDemolished);
        if (toRepair.Count == 0)
            return;

        if (repairDuration <= 0f)
        {
            foreach (RigidEntry e in toRepair)
                e.rigid.ResetRigid();
            return;
        }

        StartCoroutine(RepairRoutine(toRepair));
    }

    private IEnumerator RepairRoutine(List<RigidEntry> toRepair)
    {
        isRepairing = true;

        var starts = new List<(Transform tm, Vector3 pos, Quaternion rot)>();
        var targets = new List<(Vector3 pos, Quaternion rot)>();

        foreach (RigidEntry e in toRepair)
        {
            // Se i frammenti non sono piu' tutti integri (es. gia' spariti per il fade),
            // niente animazione: ripristino immediato di questo oggetto.
            if (!CanAnimate(e))
            {
                e.rigid.ResetRigid();
                continue;
            }

            // Posa in cui l'originale tornera' dopo ResetRigid()
            Matrix4x4 initial = Matrix4x4.TRS(
                e.rigid.physics.initPosition,
                e.rigid.physics.initRotation,
                e.rigid.physics.initScale);

            for (int i = 0; i < e.fragments.Count; i++)
            {
                RayfireRigid frag = e.fragments[i];
                FreezeFragment(frag);

                Matrix4x4 target = initial * e.fragmentsRelativeToOriginal[i];
                starts.Add((frag.transform, frag.transform.position, frag.transform.rotation));
                targets.Add((target.GetPosition(), target.rotation));
            }
        }

        float elapsed = 0f;
        while (elapsed < repairDuration)
        {
            elapsed += Time.deltaTime;
            float k = repairCurve.Evaluate(Mathf.Clamp01(elapsed / repairDuration));
            for (int i = 0; i < starts.Count; i++)
            {
                if (starts[i].tm == null) continue;
                starts[i].tm.SetPositionAndRotation(
                    Vector3.LerpUnclamped(starts[i].pos, targets[i].pos, k),
                    Quaternion.SlerpUnclamped(starts[i].rot, targets[i].rot, k));
            }
            yield return null;
        }

        // Pezzi esattamente al loro posto, poi sostituisco con l'oggetto intero
        for (int i = 0; i < starts.Count; i++)
        {
            if (starts[i].tm != null)
                starts[i].tm.SetPositionAndRotation(targets[i].pos, targets[i].rot);
        }

        foreach (RigidEntry e in toRepair)
        {
            if (e.IsDemolished)
                e.rigid.ResetRigid(); // distrugge i frammenti e riattiva l'originale alla posa iniziale
            e.fragments = null;
            e.fragmentsRelativeToOriginal = null;
        }

        isRepairing = false;
    }

    private static bool CanAnimate(RigidEntry e)
    {
        if (e.fragments == null || e.fragmentsRelativeToOriginal == null)
            return false;

        foreach (RayfireRigid frag in e.fragments)
        {
            if (frag == null || !frag.gameObject.activeInHierarchy) return false;
            if (frag.fading.state != 0) return false; // gia' in fase di fade
        }
        return true;
    }

    // Il frammento non deve piu' cadere, urtare o spostarsi per conto suo
    private static void FreezeFragment(RayfireRigid frag)
    {
        frag.StopAllCoroutines(); // ferma i coroutine di RayFire (fade, attivazione...)

        Rigidbody rb = frag.GetComponent<Rigidbody>();
        if (rb != null)
        {
            if (!rb.isKinematic)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
            rb.isKinematic = true;
            rb.detectCollisions = false;
        }

        foreach (Collider c in frag.GetComponentsInChildren<Collider>())
            c.enabled = false;
    }
}
