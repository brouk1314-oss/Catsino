using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using static CasinoText;

public sealed partial class CasinoPrototype
{
    bool developerMenu, developerChordHeld;
    bool fullResetInProgress;
    bool developerOneHitKill;
    const float DeveloperOneHitDamage = 9999;
    float previousTimeScale, developerOpenedAt;
    int developerSlot, developerWeapon;
    string developerFeedback;
    enum DeveloperPage { Tools, Weapons, Rules }
    DeveloperPage developerPage;
    const int NormalDeveloperRule = -2;
    int nextDeveloperRule = NormalDeveloperRule, developerRoomRule = NormalDeveloperRule;
    int developerRuleChoice;
    void OpenDeveloperMenu(bool chooseRule = false)
    {
        if (developerMenu || !choiceCanvas) return;
        developerMenu = true;
        developerPage = chooseRule ? DeveloperPage.Rules : DeveloperPage.Tools;
        developerFeedback = "";
        developerRuleChoice = nextDeveloperRule + 2;
        developerSlot = Mathf.Clamp(slot, 0, Mathf.Max(0, bag.Count - 1));
        developerOpenedAt = Time.unscaledTime;
        previousTimeScale = Time.timeScale;
        Time.timeScale = 0;
    }

    void PrepareDeveloperRoomRule(bool isBoss)
    {
        developerRoomRule = isBoss ? NormalDeveloperRule : nextDeveloperRule;
        if (!isBoss) nextDeveloperRule = NormalDeveloperRule;
    }

    void ResetDeveloperRules()
    {
        nextDeveloperRule = developerRoomRule = NormalDeveloperRule;
        developerRuleChoice = 0;
    }

    string DeveloperRuleName(int choice) => choice switch
    {
        0 => T("dev.rule.normal"),
        1 => T("common.none"),
        _ => T(new[] { "dev.rule.fire", "dev.rule.stillness", "dev.rule.dash", "dev.rule.shield", "dev.rule.summon", "dev.rule.rage" }[choice - 2])
    };

    void ApplyDeveloperRuleChoice()
    {
        nextDeveloperRule = developerRuleChoice - 2;
        CloseDeveloperMenu();
    }

    bool HandleDeveloperInput()
    {
        var keys = Keyboard.current;
        if (roomVisualTest) { if (keys != null && keys.escapeKey.wasPressedThisFrame) roomVisualTest.Close(); return true; }
        if (keys == null) return developerMenu;
        bool chord = keys.zKey.isPressed && keys.xKey.isPressed && keys.cKey.isPressed;
        bool pressed = chord && !developerChordHeld;
        developerChordHeld = chord;
        if (developerMenu)
        {
            if (pressed || keys.escapeKey.wasPressedThisFrame) CloseDeveloperMenu();
            return true;
        }
        if (!pressed || !choiceCanvas) return false;
        OpenDeveloperMenu();
        return true;
    }

    void CloseDeveloperMenu()
    {
        if (roomVisualTest) roomVisualTest.Close();
        if (!developerMenu) return;
        developerMenu = false;
        Time.timeScale = previousTimeScale;
        if (phase == Phase.Reels) reelsEndAt += Time.unscaledTime - developerOpenedAt;
    }

    void DrawDeveloperMenu()
    {
        if (developerPage == DeveloperPage.Weapons) { DrawDeveloperWeapons(); return; }
        if (developerPage == DeveloperPage.Rules) { DrawDeveloperRules(); return; }
        Title(T("dev.title"));
        Describe(T("dev.help") + "\n" + T("dev.reset.help"));
        if (Choice(T("dev.weapons"))) developerPage = DeveloperPage.Weapons;
        if (Choice(T("dev.rules")))
        {
            developerRuleChoice = nextDeveloperRule + 2;
            developerPage = DeveloperPage.Rules;
        }
        if (Choice(T("dev.reset")))
        {
            FullyResetGame();
            return;
        }
        if (Choice(T(developerOneHitKill ? "dev.onehit.on" : "dev.onehit.off")))
            developerOneHitKill = !developerOneHitKill;
        if (Choice("Room Visual Test")) StartRoomVisualTest();
    }

    void FullyResetGame()
    {
        if (fullResetInProgress) return;
        fullResetInProgress = true;
        // Game saves live in PlayerPrefs. Authored assets and Inspector tuning are not save data.
        PlayerPrefs.DeleteAll();
        PlayerPrefs.Save();
        CloseDeveloperMenu();
        Time.timeScale = 1;

        Scene scene = gameObject.scene;
        SceneManager.sceneLoaded += OnFullResetSceneLoaded;
#if UNITY_EDITOR
        // Gym is an editor scene and is not included in the player build scene list.
        if (scene.buildIndex < 0)
        {
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(scene.path,
                new LoadSceneParameters(LoadSceneMode.Single));
            return;
        }
#endif
        SceneManager.LoadSceneAsync(scene.path, LoadSceneMode.Single);
    }

    static void OnFullResetSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        SceneManager.sceneLoaded -= OnFullResetSceneLoaded;
        // RuntimeInitializeOnLoadMethod only creates the prototype at startup.
        Install();
        var prototype = FindFirstObjectByType<CasinoPrototype>();
        var keys = Keyboard.current;
        if (prototype)
            prototype.developerChordHeld = keys != null && keys.zKey.isPressed && keys.xKey.isPressed && keys.cKey.isPressed;
    }

    void DrawDeveloperRules()
    {
        Title(T("dev.rules"));
        Describe(T("dev.rule.help"));
        Cycle(T("dev.rule.choice", DeveloperRuleName(developerRuleChoice)), ref developerRuleChoice, Rules.Length + 2);
        Describe(developerRuleChoice >= 2 ? RoomRuleText(developerRuleChoice - 2) : "");
        choiceCanvas.SkipChoices(2);
        if (Choice(T("dev.rule.apply"))) ApplyDeveloperRuleChoice();
    }

    void DrawDeveloperWeapons()
    {
        Title(T("dev.title"));
        Describe(string.IsNullOrEmpty(developerFeedback) ? T("dev.help") : developerFeedback);
        bool equipped = bag.Count > 0;
        int count = Weapons.Length;
        foreach (string[] variants in VariantNames) count += variants.Length;
        Weapon replacement = DeveloperWeaponAt(developerWeapon);
        Cycle(equipped ? T("dev.slot", developerSlot + 1, WeaponDisplayName(bag[developerSlot])) : T("dev.empty"),
            ref developerSlot, Mathf.Max(1, bag.Count), equipped);
        Cycle(T("dev.replace", WeaponDisplayName(replacement)), ref developerWeapon, count, equipped);
        if (Choice(T("dev.apply"), equipped))
        {
            // Read the current indices again, in case this frame changed a selector.
            replacement = DeveloperWeaponAt(developerWeapon);
            Weapon previous = bag[developerSlot];
            if (previous.orbit) Destroy(previous.orbit.gameObject);
            foreach (Transform orbit in previous.extraOrbits)
                if (orbit) Destroy(orbit.gameObject);
            replacement.rarity = previous.rarity;
            replacement.energy = MaxEnergy(replacement);
            bag[developerSlot] = replacement;
            if (developerSlot == slot) charge = specialCharge = 0;
            developerFeedback = T("dev.done", developerSlot + 1);
        }
    }

    Weapon DeveloperWeaponAt(int index)
    {
        if (index < Weapons.Length) return CreateWeapon(index, -1);
        index -= Weapons.Length;
        for (int type = 0; type < VariantNames.Length; type++)
        {
            if (index < VariantNames[type].Length) return CreateWeapon(type, index);
            index -= VariantNames[type].Length;
        }
        return CreateWeapon(0, -1);
    }
}
