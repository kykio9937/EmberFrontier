using MedusaHorror.Gameplay;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using MedusaHorror.Core;
using System.Collections;
using System.Linq;
public class ChapterSmoke : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (!System.Environment.GetCommandLineArgs().Contains("-chapterSmoke")) return;
        var go=new GameObject("ChapterSmoke");
        DontDestroyOnLoad(go);
        go.AddComponent<ChapterSmoke>();
    }
    IEnumerator Battle(int i)
    {
        if(i==1)
        {
            var b=FindObjectOfType<MedusaBoss>();
            if(!b){Debug.LogError("[Battle] missing boss");yield break;}
            b.TakeDamage(b.Health*.65f);
            yield return new WaitForSecondsRealtime(.4f);
            var pulse=GameObject.Find("PulseCharge");
            Debug.Log("[Battle] warning="+(pulse && pulse.GetComponent<RectTransform>().sizeDelta.x>0)+" charging="+b.PulseCharging);
            b.TakeDamage(b.Health);
            yield return new WaitForSecondsRealtime(2);
            int coins=SaveSystem.Data.coins;
            Debug.Log("[Battle] defeated="+ExitPortal.BossDefeated+" coins="+coins);
            if(!ExitPortal.BossDefeated || !CheckpointSystem.Capture("首领验收"))yield break;
            for(int k=0;k<3;k++)
            {
                if(!CheckpointSystem.Load())yield break;
                yield return null;
                while(SceneLoader.IsLoading || CheckpointSystem.Restoring)yield return null;
                yield return new WaitForSecondsRealtime(.4f);
                bool valid=ExitPortal.BossDefeated && !FindObjectOfType<MedusaBoss>() && SaveSystem.Data.coins==coins;
                Debug.Log("[Battle] reload="+k+" ok="+valid+" coins="+SaveSystem.Data.coins);
                if(!valid)yield break;
            }
            battlePass++;
        }
        if(i!=3)yield break;
        var s=FortressSiege.Instance;
        var d=SaveSystem.Data;
        if(!s || !CheckpointSystem.Capture("攻城前"))yield break;
        if(s.CanPrepare)s.Prepare();
        if(!s.Preparing){Debug.LogError("[Battle] 无法进入备战");yield break;}
        float seconds=d.siegeSeconds;
        Debug.Log("[Battle] preparing="+seconds);
        float deadline=Time.realtimeSinceStartup+seconds+20;
        while(s.Preparing && Time.realtimeSinceStartup<deadline)yield return null;
        if(!s.Fighting || d.siegeSeconds>0){Debug.LogError($"[Battle] 备战未正常结束 remaining={d.siegeSeconds} scale={Time.timeScale} focus={Application.isFocused} blocked={MedusaHorror.Player.InputReader.blocked}");yield break;}
        for(int w=0;w<3;w++)
        {
            float until=Time.realtimeSinceStartup+35;
            SiegeEnemy[] units;
            do {
                yield return new WaitForSecondsRealtime(.25f);
                units=FindObjectsOfType<SiegeEnemy>().Where(x=>!x.GetComponent<Monster>().IsDead).ToArray();
            } while(units.Length==0 && Time.realtimeSinceStartup<until);
            Debug.Log("[Battle] wave="+w+" count="+units.Length+" boss="+units.Count(x=>x.boss)+" ranged="+units.Count(x=>x.ranged));
            if(units.Length!=(w==1&&TrailSite.Ready(4)?5:new[]{5,8,12}[w]) || units.Count(x=>x.boss)!=(w==2?1:0))yield break;
            foreach(var unit in units)unit.GetComponent<Monster>().TakeDamage(9999);
        }
        yield return new WaitForSecondsRealtime(1);
        int balance=d.coins;
        int kits=Inventory.Count("supply_medkit");
        yield return new WaitForSecondsRealtime(10);
        bool win=d.fortressOutcome==2 && d.fortressRewardClaimed && FortressSiege.TransitUnlocked && d.coins-balance==700 && Inventory.Count("supply_medkit")==kits+3;
        Debug.Log("[Battle] win="+win+" delta="+(d.coins-balance)+" kits="+(Inventory.Count("supply_medkit")-kits));
        if(win)battlePass++;
        if(!CheckpointSystem.Load())yield break;
        yield return null;
        while(SceneLoader.IsLoading || CheckpointSystem.Restoring)yield return null;
        s=FortressSiege.Instance;
        s.Prepare();s.Begin();
        s.HitShield(s.Shield);
        yield return new WaitForSecondsRealtime(1);
        d=SaveSystem.Data;
        var pos=FindObjectOfType<MedusaHorror.Player.ThirdPersonController>().transform.position;
        bool loss=d.wanderer && d.fortressOutcome==3 && Vector3.Distance(pos,MedusaHorror.Gameplay.VillageTrail.Safe)<4 && !FortressSiege.TransitUnlocked;
        Debug.Log("[Battle] loss="+loss+" pos="+pos+" hp="+d.health);
        if(loss)battlePass++;
    }
    // 只在章节演示的临时数据上检查经验条，恢复后继续武器与战斗回归。
    IEnumerator CheckExperience(string folder, SaveData data)
    {
        var hud = FindObjectOfType<MedusaHorror.UI.ExpHud>();
        if (!hud || !SaveSystem.DemoActive) { Application.Quit(5); yield break; }
        var track = hud.transform.Find("ExpCanvas/Experience/BarBg") as RectTransform;
        var fill = track.Find("BarFill").GetComponent<Image>();
        int level = data.level;
        float xp = data.xp;
        bool passed = true;
        foreach (int percent in new[] { 0, 50, 100 })
        {
            data.level = percent == 100 ? Progression.MaxLevel : level;
            data.xp = percent == 50 ? Progression.XpToNext * .5f : 0f;
            yield return null;
            yield return new WaitForEndOfFrame();
            var center = track.TransformPoint(track.rect.center);
            bool ok = track.gameObject.activeInHierarchy && Mathf.Abs(center.x - Screen.width * .5f) < 2f
                && center.y > 0f && center.y < Screen.height * .15f
                && fill.color.g > fill.color.r && fill.color.g > fill.color.b
                && Mathf.Abs(fill.rectTransform.rect.width - track.rect.width * percent / 100f) < 1f;
            Debug.Log($"[XP] percent={percent} center={center} ok={ok}");
            passed &= ok;
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder,"Experience"+percent+".png"));
            yield return new WaitForSecondsRealtime(.3f);
        }
        data.level = level;
        data.xp = xp;
        if (!passed) Application.Quit(5);
    }

    int battlePass;
    IEnumerator RecordCombo(MedusaHorror.Player.MeleeWeapon sword,string folder,string prefix)
    {
        yield return new WaitForSecondsRealtime(1);
        for(int i=0;i<3;i++)
        {
            sword.Swing();
            Debug.Log("[Cut] "+prefix+" step="+sword.LastComboStep+" recovery="+sword.RecoveryDuration);
            int k=0;
            while(!sword.Ready && k<60)
            {
                ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder,prefix+i+"_"+k.ToString("00")+".png"));
                k++;
                yield return new WaitForSecondsRealtime(.04f);
            }
        }
    }
    IEnumerator Start()
    {
        Application.runInBackground=true;
        Application.targetFrameRate=60;
        yield return new WaitForSecondsRealtime(1);
        string folder=System.IO.Path.GetDirectoryName(Application.dataPath);
        ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder,"Home.png"));
        yield return new WaitForSecondsRealtime(.6f);
        var original=SaveSystem.Data;
        int passed=0;
        bool hands=System.Environment.GetCommandLineArgs().Contains("-handsCheck");
        for(int i=hands?2:0;i<(hands?3:7);i++)
        {
            var menu=FindObjectOfType<MedusaHorror.UI.MainMenuScreen>();
            var main=menu.GetComponentsInChildren<Button>().First(b=>b.name=="Item3");
            main.onClick.Invoke();
            yield return null;
            if(i==0)
            {
                ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder,"Chapters.png"));
                yield return new WaitForSecondsRealtime(.6f);
            }
            var row=menu.GetComponentsInChildren<Button>().First(b=>b.name=="Chapter"+i);
            row.onClick.Invoke();
            yield return null;
            while(SceneLoader.IsLoading)yield return null;
            yield return new WaitForSecondsRealtime(i==0?6:2);
            var hero=FindObjectOfType<MedusaHorror.Player.ThirdPersonController>();
            var scene=SceneManager.GetActiveScene().name;
            var d=SaveSystem.Data;
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder,"Scene"+i+".png"));
            bool ok=SaveSystem.DemoActive && d!=original && hero!=null && scene==(i<2?"W1_Hospital":i<5?"W2_Stronghold":i==5?"W3_Subway":"W4_NeonStreet") && d.level==new[]{1,5,10,15,15,20,20}[i] && CheckpointSystem.HasCheckpoint;
            if(i==1)
            {
                var route=IsolationRoute.Active;
                bool ready=hero && route && route.boss && route.Zone==2 && route.Access==2 &&
                    W1ObjectiveState.Complete && Vector3.Distance(hero.transform.position,route.nodes[6].position)<3.5f &&
                    Physics.Raycast(hero.transform.position+Vector3.up*.3f,Vector3.down,1.2f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
                Debug.Log("[Duel] ready="+ready+" access="+route?.Access+" clues="+W1ObjectiveState.Count);
                ok &= ready;
            }
            if(i==4)ok &= d.wanderer && d.fortressOutcome==3;
            if(!hero){Debug.LogError("Missing hero in "+scene);Application.Quit(3);yield break;}
            Debug.Log("[CHAPTER] "+i+" ok="+ok+" "+scene+" pos="+hero.transform.position+" hp="+d.health+" level="+d.level+" cp="+CheckpointSystem.HasCheckpoint);
            if(!SaveSystem.DemoActive){Application.Quit(4);yield break;}
            if(i==1 || i==3 || i==6)
            {
                int frames=Time.frameCount;
                float t=Time.realtimeSinceStartup;
                yield return new WaitForSecondsRealtime(4);
                Debug.Log("[Sample] "+scene+" fps="+(Time.frameCount-frames)/(Time.realtimeSinceStartup-t)+" size="+Screen.width+"x"+Screen.height+" gpu="+SystemInfo.graphicsDeviceName);
            }
            if (i == 2 && System.Environment.GetCommandLineArgs().Contains("-checkExperience"))
                yield return CheckExperience(folder, d);
            if(i==1 || i==2)
            {
                var gear=hero.GetComponent<MedusaHorror.Player.WeaponLoadout>();
                bool toggle=MedusaHorror.Player.PlayerViewMode.Toggle(gear);
                gear.Equip(MedusaHorror.Player.WeaponKind.Rifle);
                yield return new WaitForSecondsRealtime(2);
                ok &= toggle==(i==2) && MedusaHorror.Player.PlayerViewMode.IsFirstPerson==(i==1)
                    && (gear.Current==MedusaHorror.Player.WeaponKind.Rifle)==(i==2)
                    && gear.rifle.inputEnabled==(i==2) && hero.GetComponents<MedusaHorror.Player.PlayerWeapon>().Length==1;
                Debug.Log("[Gear] lv="+d.level+" toggle="+toggle+" first="+MedusaHorror.Player.PlayerViewMode.IsFirstPerson+" weapon="+gear.Current+" gun="+gear.rifle.inputEnabled);
                ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder,"Gear"+i+".png"));
                yield return new WaitForSecondsRealtime(.6f);
                if(i==2)
                {
                    ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder,"ThirdGun.png"));
                    yield return new WaitForSecondsRealtime(.45f);
                    gear.Equip(MedusaHorror.Player.WeaponKind.Sword);
                    yield return new WaitForSecondsRealtime(2);
                    ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder,"ThirdBlade.png"));
                    yield return new WaitForSecondsRealtime(.35f);
                    yield return RecordCombo(gear.sword,folder,"Third");
                    gear.Equip(MedusaHorror.Player.WeaponKind.Rifle);
                    yield return new WaitForSecondsRealtime(2);
                    MedusaHorror.Player.PlayerViewMode.Toggle(gear);
                    yield return new WaitForSecondsRealtime(.6f);
                    ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder,"RifleReady.png"));
                    yield return new WaitForSecondsRealtime(.35f);
                    var view=GameObject.Find("NovaView");
                    var mesh=view ? view.GetComponentInChildren<SkinnedMeshRenderer>() : null;
                    bool visible=mesh && mesh.enabled && mesh.sharedMesh && mesh.sharedMesh.subMeshCount==1;
                    var muzzle=view ? view.GetComponentsInChildren<Transform>().FirstOrDefault(t=>t.name=="Muzzle") : null;
                    var camera=Camera.main;
                    var point=muzzle && camera ? camera.WorldToViewportPoint(muzzle.position) : Vector3.zero;
                    visible &= point.z>0 && point.x>0 && point.x<1 && point.y>0 && point.y<1;
                    Debug.Log("[NOVA] muzzle viewport="+point);
                    int before=gear.rifle.AmmoInMagazine;
                    gear.rifle.DebugFireOnce();
                    yield return new WaitForSecondsRealtime(.3f);
                    bool fired=before>0 && gear.rifle.AmmoInMagazine==before-1;
                    gear.rifle.RestoreAmmo(1,60);
                    gear.rifle.TryReload();
                    yield return new WaitForSecondsRealtime(.48f);
                    ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder,"Reload.png"));
                    yield return new WaitForSecondsRealtime(1.6f);
                    bool loaded=gear.rifle.AmmoInMagazine==gear.rifle.MagazineSize && gear.rifle.ReserveAmmo==61-gear.rifle.MagazineSize;
                    Debug.Log($"[NOVA] arms={visible} fired={fired} reload={loaded}");
                    ok &= visible && fired && loaded;
                    gear.Equip(MedusaHorror.Player.WeaponKind.Rifle);
                    yield return new WaitForSecondsRealtime(2f);
                    ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder,"Rifle.png"));
                    yield return new WaitForSecondsRealtime(.35f);
                    gear.Equip(MedusaHorror.Player.WeaponKind.Sword);
                    yield return new WaitForSecondsRealtime(2f);
                    ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder,"Blade.png"));
                    yield return new WaitForSecondsRealtime(.35f);
                    yield return RecordCombo(gear.sword,folder,"First");
                    var arms=hero.GetComponent<MedusaHorror.Player.FirstPersonArms>();
                    Debug.Log("[Arms] ready="+arms.Ready+" lengthError="+arms.MaxArmLengthError);
                    Debug.Log("[Gear] first="+MedusaHorror.Player.PlayerViewMode.IsFirstPerson+" weapon="+gear.Current);
                }
            }
            yield return Battle(i); SceneLoader.Load("MainMenu");
            yield return null;
            while(SceneLoader.IsLoading)yield return null;
            yield return new WaitForSecondsRealtime(.6f);
            if(ok && !SaveSystem.DemoActive && SaveSystem.Data==original)passed++;
        }
        Debug.Log("[CHAPTER] total="+passed);
        Debug.Log("[Battle] total="+battlePass); Application.Quit((hands?passed==1:passed==7 && battlePass==3)?0:2);
    }
}
