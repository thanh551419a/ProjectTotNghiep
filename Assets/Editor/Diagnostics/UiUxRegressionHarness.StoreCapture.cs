using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Simulation;
using Spike.Meta;
using Spike.UI.Meta;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Spike.Editor.Diagnostics
{
    public static partial class UiUxRegressionHarness
    {
        public static string CaptureGameViewPng(string outputPath, int expectedW, int expectedH)
        {
            const BindingFlags bf = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
            Directory.CreateDirectory(Path.GetDirectoryName(outputPath) ?? ".");

            Canvas.ForceUpdateCanvases();
            EditorApplication.QueuePlayerLoopUpdate();

            Type gvType = typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.GameView");
            UnityEngine.Object[] gvs = gvType != null ? Resources.FindObjectsOfTypeAll(gvType) : Array.Empty<UnityEngine.Object>();
            if (gvs == null || gvs.Length == 0)
            {
                return "ERR:NoGameView";
            }

            EditorWindow gvWin = gvs[0] as EditorWindow;
            gvWin?.Focus();
            gvWin?.Repaint();
            UnityEditorInternal.InternalEditorUtility.RepaintAllViews();

            RenderTexture rt = gvType.GetField("m_RenderTexture", bf)?.GetValue(gvs[0]) as RenderTexture;
            if (rt == null || !rt.IsCreated())
            {
                return "ERR:NoRenderTexture";
            }

            int w = rt.width;
            int h = rt.height;
            RenderTexture prev = RenderTexture.active;
            RenderTexture.active = rt;
            Texture2D rawTex = new Texture2D(w, h, TextureFormat.RGB24, mipChain: false, linear: false);
            rawTex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            rawTex.Apply(false, false);
            RenderTexture.active = prev;

            // Direct3D11 GameView m_RenderTexture stores row 0 at top of screen; flip vertically if needed.
            if (SystemInfo.graphicsUVStartsAtTop)
            {
                Color32[] src = rawTex.GetPixels32();
                Color32[] dst = new Color32[src.Length];
                for (int y = 0; y < h; y++)
                {
                    Array.Copy(src, y * w, dst, (h - 1 - y) * w, w);
                }
                rawTex.SetPixels32(dst);
                rawTex.Apply(false, false);
            }

            Texture2D finalTex = rawTex;
            if (w != expectedW || h != expectedH)
            {
                RenderTexture scaleRt = RenderTexture.GetTemporary(expectedW, expectedH, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                Graphics.Blit(rawTex, scaleRt);
                RenderTexture.active = scaleRt;
                finalTex = new Texture2D(expectedW, expectedH, TextureFormat.RGB24, mipChain: false, linear: false);
                finalTex.ReadPixels(new Rect(0, 0, expectedW, expectedH), 0, 0);
                finalTex.Apply(false, false);
                RenderTexture.active = prev;
                RenderTexture.ReleaseTemporary(scaleRt);
                UnityEngine.Object.DestroyImmediate(rawTex);
            }

            byte[] pngBytes = finalTex.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(finalTex);
            File.WriteAllBytes(outputPath, pngBytes);
            return $"OK:{w}x{h}->{expectedW}x{expectedH} ({pngBytes.Length}B)";
        }

        public static string SetupRichStoreShowcaseSave()
        {
            BackupIsolatedPlayerSave();

            SpikeSettingsService.Instance.SetLanguage("en", autoSave: false);
            SpikeSettingsService.Instance.UpdateAll(
                bgmMuted: false,
                sfxMuted: false,
                bgmVolume01: 0.80f,
                sfxVolume01: 0.85f,
                useTouchControls: true,
                autoSave: false);

            SpikeMetaDataService svc = SpikeMetaDataService.Instance;
            svc.EnsureInitialized();
            PlayerSaveData pd = svc.PlayerData;
            pd.accountLevel = 12;
            pd.accountExp = 1450;
            pd.gold = 48500;
            pd.upgradeExp = 32400;
            pd.diamonds = 125;

            // Unlock several athletes (including S-rank RYUJI ACE, A+ Z. HAYASHI, A V. KAGAMI, A H. REN, B+ S. KURODA, C K. TANAKA)
            string[] showcaseChars =
            {
                "char_ryuji_ace", "char_z_hayashi", "char_v_kagami",
                "char_h_ren", "char_a_morita", "char_s_kuroda",
                "char_j_fujimoto", "char_k_tanaka", "char_m_sato"
            };
            if (pd.ownedCharacters == null) pd.ownedCharacters = new List<OwnedCharacterData>();
            pd.ownedCharacters.Clear();
            for (int i = 0; i < showcaseChars.Length; i++)
            {
                CharacterBaseData cb = svc.BaseData.GetCharacter(showcaseChars[i]);
                if (cb == null) continue;
                OwnedCharacterData oc = OwnedCharacterData.CreateFromBase(cb);
                if (cb.id == "char_ryuji_ace")
                {
                    oc.level = 19;
                    oc.spentAtkPoints = 60;
                    oc.spentJmpPoints = 60;
                    oc.spentSpdPoints = 40;
                    oc.spentDefPoints = 20;
                    oc.attack = cb.baseAttack + 60 + 6;
                    oc.jump = cb.baseJump + 60 + 5;
                    oc.speed = cb.baseSpeed + 40 + 2;
                    oc.defense = cb.baseDefense + 20 + 2;
                    oc.breakthroughTier = 3;
                    oc.bonusAtkFromBt = 6;
                    oc.bonusJmpFromBt = 5;
                    oc.bonusSpdFromBt = 2;
                    oc.bonusDefFromBt = 2;
                }
                else if (cb.id == "char_z_hayashi")
                {
                    oc.level = 11;
                    oc.spentAtkPoints = 40;
                    oc.spentJmpPoints = 40;
                    oc.spentSpdPoints = 20;
                    oc.attack = cb.baseAttack + 40;
                    oc.jump = cb.baseJump + 40;
                    oc.speed = cb.baseSpeed + 20;
                    oc.breakthroughTier = 2;
                }
                pd.ownedCharacters.Add(oc);
            }
            pd.equippedCharacterId = "char_ryuji_ace";
            SpikeMetaSession.SelectedCharacterId = "char_ryuji_ace";

            // Unlock stages up to Stage 07 with realistic star ratings
            if ( svc.BaseData.stages != null)
            {
                for (int i = 0; i < svc.BaseData.stages.Count; i++)
                {
                    StageBaseData st = svc.BaseData.stages[i];
                    StageProgressData sp = svc.GetStageProgress(st.id);
                    if (sp == null) continue;
                    sp.unlocked = i <= 7;
                    if (i < 5)
                    {
                        sp.bestStars = 3;
                        sp.threeStarDiamondClaimed = true;
                    }
                    else if (i == 5 || i == 6)
                    {
                        sp.bestStars = 2;
                    }
                    else
                    {
                        sp.bestStars = 0;
                    }
                }
            }

            if (pd.breakthroughMaterials == null)
            {
                pd.breakthroughMaterials = new List<BreakthroughMaterialEntry>();
            }
            pd.breakthroughMaterials.Clear();
            (string rarity, int count)[] stoneSeeds =
            {
                ("S", 4),
                ("A+", 5),
                ("A", 8),
                ("B+", 9),
                ("C", 12)
            };
            for (int i = 0; i < stoneSeeds.Length; i++)
            {
                string rar = stoneSeeds[i].rarity;
                pd.breakthroughMaterials.Add(new BreakthroughMaterialEntry
                {
                    materialKey = BreakthroughMaterialEntry.GetMaterialKey("WS", rar),
                    position = "WS",
                    rarity = rar,
                    count = stoneSeeds[i].count
                });
            }

            return "ShowcaseSaveReady";
        }

        public static void HideDevOverlaysForCleanStoreShot()
        {
            string[] hideNames =
            {
                "LayoutEditToggleButton",
                "RamStatsToggleButton",
                "RamStatsEditorPanel",
                "InputTraceHudRoot",
                "P02_InputTraceOverlay"
            };
            for (int i = 0; i < hideNames.Length; i++)
            {
                GameObject go = GameObject.Find(hideNames[i]);
                if (go != null && go.activeSelf)
                {
                    go.SetActive(false);
                }
            }

            // Also ensure no DebugHitboxRect is active
            SimulationEntityReader[] readers = UnityEngine.Object.FindObjectsByType<SimulationEntityReader>(FindObjectsSortMode.None);
            for (int i = 0; i < readers.Length; i++)
            {
                Transform dbg = readers[i].transform.Find("DebugHitboxRect");
                if (dbg != null && dbg.gameObject.activeSelf)
                {
                    dbg.gameObject.SetActive(false);
                }
            }
            Canvas.ForceUpdateCanvases();
        }
    }
}

