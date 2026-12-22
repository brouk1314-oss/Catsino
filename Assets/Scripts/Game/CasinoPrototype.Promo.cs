using System;
using System.Collections;
using System.IO;
using UnityEngine;

// Opt-in only: launch with --promo-capture <empty output directory>.
// Uses the current scene art, combat logic and weapon tuning.
// Promotional captures hide UI by default; --promo-show-ui explicitly includes it.
public sealed partial class CasinoPrototype
{
    const int PromoFps = 25;
    const int PromoFrames = PromoFps * 10;
    bool promoCaptureActive, promoRecording, promoShowUi;
    bool PromoHideUi => promoCaptureActive && !promoShowUi;
    int promoFrame, promoWave;

    IEnumerator Start()
    {
        string[] args = Environment.GetCommandLineArgs();
        int index = Array.IndexOf(args, "--promo-capture");
        if (index < 0) yield break;
        if (index + 1 >= args.Length) throw new ArgumentException("Missing capture directory.");
        string directory = Path.GetFullPath(args[index + 1]);
        Directory.CreateDirectory(directory);
        if (Directory.GetFiles(directory, "frame_*.png").Length != 0)
            throw new IOException("Capture directory already contains frames: " + directory);

        Application.runInBackground = true;
        QualitySettings.vSyncCount = 0;
        Time.captureFramerate = PromoFps;
        UnityEngine.Random.InitState(9173);
        promoCaptureActive = true;
        promoShowUi = Array.IndexOf(args, "--promo-show-ui") >= 0;
        HidePromoUi();
        // Keep the take in the test-room flow, without settling a normal run.
        gym = true;
        gymEnemy = (int)Kind.Chip + 1;
        gymRoom = 1;
        buff = debuff = rule = -1;
        bag.Clear();
        bag.Add(CreateWeapon(0, -1));
        bag.Add(CreateWeapon(1, 0));
        bag.Add(CreateWeapon(2, 0));
        slot = 0;
        StartFight(false, gymEncounter: true);
        cat.position = new Vector3(0, 0, -2);
        for (int i = 0; i < enemies.Count; i++)
        {
            float angle = (i - 2.5f) * .42f;
            enemies[i].body.position = new Vector3(Mathf.Sin(angle) * 3.7f, 0, Mathf.Cos(angle) * 3.7f);
        }
        for (int i = 0; i < 5; i++)
            Spawn(i % 2 == 0 ? Kind.Chip : Kind.Guard, new Vector3((i - 2) * 1.3f, 0, 3.5f));
        Cursor.visible = false;
        // Give UI layout and shaders time to settle before the first saved frame.
        for (int i = 0; i < 12; i++) yield return null;
        promoRecording = true;
        var endOfFrame = new WaitForEndOfFrame();
        for (promoFrame = 0; promoFrame < PromoFrames; promoFrame++)
        {
            yield return endOfFrame;
            Texture2D frame = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(directory, "frame_" + promoFrame.ToString("D4") + ".png"), frame.EncodeToPNG());
            Destroy(frame);
        }
        promoRecording = false;
        Time.captureFramerate = 0;
        File.WriteAllText(Path.Combine(directory, "capture.json"),
            "{\"fps\":25,\"frames\":250,\"duration\":10,\"uiVisible\":" +
            (promoShowUi ? "true" : "false") + ",\"width\":" + Screen.width + ",\"height\":" + Screen.height + "}");
        Debug.Log("PROMO_CAPTURE_COMPLETE " + directory);
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit(0);
#endif
    }

    void HidePromoUi()
    {
        if (!PromoHideUi) return;
        // Also cover canvases created or re-enabled by UI code during the take.
        foreach (Canvas canvas in FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            canvas.enabled = false;
    }

    void HandlePromoPlayer(float dt)
    {
        if (!promoRecording) return;
        float t = promoFrame / (float)PromoFps;
        int desiredSlot = t < 2.8f ? 0 : t < 6 ? 1 : 2;
        if (slot != desiredSlot)
        {
            ReleaseCerberus(bag[slot]);
            slot = desiredSlot;
            charge = specialCharge = 0;
            Debug.Log("PROMO_WEAPON_SWITCH " + t + " " + WeaponName(bag[slot]));
        }
        int wave = t < 3 ? 0 : t < 6.3f ? 1 : 2;
        if (wave > promoWave)
        {
            promoWave = wave;
            for (int i = 0; i < 4; i++)
                Spawn(i % 2 == 0 ? Kind.Chip : Kind.Cards,
                    LimitPlayer(cat.position + new Vector3((i - 1.5f) * 1.5f, 0, 4.5f)));
        }
        Enemy nearest = null;
        float distance = float.MaxValue;
        foreach (Enemy enemy in enemies)
        {
            float d = (enemy.body.position - cat.position).sqrMagnitude;
            if (d < distance) { distance = d; nearest = enemy; }
        }
        if (enemies.Count < 2 && t < 9.3f)
            Spawn(Kind.Chip, LimitPlayer(cat.position + cat.forward * 4 + cat.right * 1.5f));
        if (nearest == null) return;
        Vector3 direction = nearest.body.position - cat.position;
        direction.y = 0;
        float range = slot == 0 ? 1.6f : 4;
        Vector3 move = direction.magnitude > range ? direction.normalized :
            slot == 0 ? Vector3.zero :
            (-direction.normalized + Vector3.Cross(Vector3.up, direction.normalized) * .45f).normalized;
        cat.position = LimitPlayer(cat.position + move * (PlayerStats.Get(CasinoStat.MoveSpeed) * dt));
        if (direction.sqrMagnitude > .001f) cat.rotation = Quaternion.LookRotation(direction);
        if (Time.time >= bag[slot].nextAttackAt && CheckMagazine(bag[slot])) Attack(false, move == Vector3.zero);
        for (int i = 0; i < bag.Count; i++)
            if (i != slot) bag[i].energy = Mathf.Min(MaxEnergy(bag[i]), bag[i].energy + balance.spareRecoveryPerSecond * dt);
        PlayerStats.RecoverDash(dt, balance.dashCooldown);
    }
}
