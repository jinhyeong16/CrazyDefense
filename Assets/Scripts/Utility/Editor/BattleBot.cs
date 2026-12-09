using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Game.Battle;
using Game.Core;
using Game.DataLoader;
using Game.UI;
using Game.UIFramework;

namespace Game.Utility.Editor
{
    public static class BattleBot
    {
        private const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;
        private const string DefaultCsvPath = "Library/qa_bot.csv";
        private const float SimStep = 0.05f;
        private const int SimStepsPerFrame = 40;
        private const double ActionInterval = 0d;
        private const int ActionsPerTick = 40;
        private const string Header = "run,stage,wave,result,seconds,time_loss,heroes,coin_place,coin_start,income,spin_cost,spins,spin_spent,shop_buys,shop_spent,upgrade_spent,timescale,hp_ratio,healers,deaths";

        private static bool _enabled;
        private static int _runTotal;
        private static int _runIndex;
        private static int _stageNumber;
        private static float _timeScale;
        private static string _csvPath;
        private static double _stuckLimit;
        private static double _lastProgressTime;
        private static string _lastSignature;

        private static BattleManager _hooked;
        private static BattleStepType _prevStep;
        private static int _prevWave;
        private static bool _matchDone;
        private static double _nextActionTime;
        private static double _lastSeconds;
        private static bool _startRequested;
        private static double _startRequestTime;

        private static int _placeCoin;
        private static int _spinCost;
        private static int _spins;
        private static int _spinSpent;
        private static int _shopBuys;
        private static int _shopSpent;
        private static int _upgradeSpent;

        private static int _waveHeroes;
        private static double _waveHpRatio;
        private static int _waveHealers;
        private static int _waveStartCoin;
        private static int _wavePlaceCoin;
        private static int _waveSpinCost;
        private static int _waveSpins;
        private static int _waveSpinSpent;
        private static int _waveShopBuys;
        private static int _waveShopSpent;
        private static int _waveUpgradeSpent;

        public static bool IsRunning => _enabled;
        public static int RunIndex => _runIndex;

        [MenuItem("Tools/Battle Bot/Run 1 Match x8")]
        private static void RunDefault()
        {
            Start(1, 1, 8f, DefaultCsvPath);
        }

        [MenuItem("Tools/Battle Bot/Stop")]
        private static void StopMenu()
        {
            Stop();
        }

        public static void Start(int stageNumber, int runCount, float timeScale, string csvPath = DefaultCsvPath, double stuckSeconds = 90d)
        {
            if (Application.isPlaying == false)
            {
                Debug.LogError("BattleBot: Play 모드에서만 시작할 수 있다");
                return;
            }
            _stageNumber = stageNumber;
            _runTotal = runCount;
            _runIndex = 0;
            _timeScale = timeScale;
            _csvPath = string.IsNullOrEmpty(csvPath) ? DefaultCsvPath : csvPath;
            _stuckLimit = stuckSeconds;
            if (File.Exists(_csvPath) == false)
            {
                File.WriteAllText(_csvPath, Header + "\n", new UTF8Encoding(false));
            }
            Unhook();
            _matchDone = true;
            _startRequested = false;
            _nextActionTime = 0d;
            _lastProgressTime = EditorApplication.timeSinceStartup;
            _lastSignature = string.Empty;
            Time.timeScale = timeScale;
            Time.maximumDeltaTime = 0.1f;
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
            _enabled = true;
        }

        public static void Stop()
        {
            EditorApplication.update -= Tick;
            _enabled = false;
            Unhook();
            if (Application.isPlaying)
            {
                Time.timeScale = 1f;
            }
        }

        private static void Tick()
        {
            if (_enabled == false)
            {
                return;
            }
            if (Application.isPlaying == false)
            {
                Stop();
                return;
            }
            var gm = GameManager.Instance;
            if (gm == null || gm.BattleMgr == null)
            {
                return;
            }
            Time.timeScale = _timeScale;
            if (CheckStuck(gm.BattleMgr))
            {
                return;
            }
            FastForward(gm.BattleMgr);
            if (EditorApplication.timeSinceStartup < _nextActionTime)
            {
                return;
            }
            _nextActionTime = EditorApplication.timeSinceStartup + ActionInterval;

            if (_matchDone)
            {
                StepBetweenMatches(gm);
                return;
            }
            for(int i = 0; i < ActionsPerTick; ++i)
            {
                StepMatch(gm.BattleMgr);
                if (gm.BattleMgr.Step == BattleStepType.Fight || gm.BattleMgr.IsFighting == false || _matchDone)
                {
                    break;
                }
            }
        }

        private static void FastForward(BattleManager m)
        {
            if (_matchDone || m.IsFighting == false || m.Phase == BattlePhaseType.Ended || m.IsIntro || m.RewardOffer != null || m.IsPaused)
            {
                return;
            }
            var wasFight = m.Step == BattleStepType.Fight;
            var waitSummon = wasFight == false && m.IsReturning == false && GetSummonCount(m) > 0;
            if (wasFight == false && m.IsReturning == false && waitSummon == false)
            {
                return;
            }
            var game = (IGameUpdate)m;
            for(int i = 0; i < SimStepsPerFrame; ++i)
            {
                if (wasFight)
                {
                    _lastSeconds = m.FightSeconds + SimStep;
                }
                game.OnUpdate(SimStep);
                if (m.Phase == BattlePhaseType.Ended || (wasFight && m.Step != BattleStepType.Fight) || (wasFight == false && m.IsReturning == false && GetSummonCount(m) == 0))
                {
                    return;
                }
            }
        }

        private static bool CheckStuck(BattleManager m)
        {
            var signature = m.Step + "|" + m.WaveIndex + "|" + m.Coin + "|" + m.HeroCount + "|" + m.WaveEnemyLeft + "|" + m.IsSpinning + "|" + m.IsFighting + "|" + _matchDone + "|" + _runIndex;
            if (signature != _lastSignature)
            {
                _lastSignature = signature;
                _lastProgressTime = EditorApplication.timeSinceStartup;
                return false;
            }
            if (EditorApplication.timeSinceStartup - _lastProgressTime < _stuckLimit)
            {
                return false;
            }
            WriteRow(m, "STUCK", false, m.WaveIndex + 1);
            Debug.LogError("BattleBot: 진행이 멈춰 중단 " + signature);
            Stop();
            return true;
        }

        private static void StepBetweenMatches(GameManager gm)
        {
            var m = gm.BattleMgr;
            if (_runIndex >= _runTotal)
            {
                Debug.Log("BattleBot: 끝 " + _csvPath);
                Stop();
                return;
            }
            if (ClickPopupConfirm<MessagePopup>() || ClickPopupConfirm<StoryCutPopup>())
            {
                return;
            }
            if (m.IsFighting)
            {
                if (_startRequested)
                {
                    _startRequested = false;
                    ++_runIndex;
                    _matchDone = false;
                }
                return;
            }
            if (_startRequested && EditorApplication.timeSinceStartup - _startRequestTime < 10d)
            {
                return;
            }
            var lobby = BaseManagement.Get<LobbyManagement>();
            var window = Object.FindFirstObjectByType<LobbyWindow>();
            var loading = Object.FindFirstObjectByType<LoadingWindow>();
            if (lobby == null || window == null || window.gameObject.activeInHierarchy == false || loading != null && loading.gameObject.activeInHierarchy)
            {
                return;
            }
            lobby.GetType().GetMethod("HandleStartClicked", Private).Invoke(lobby, new object[] { _stageNumber });
            _startRequested = true;
            _startRequestTime = EditorApplication.timeSinceStartup;
        }

        private static void StepMatch(BattleManager m)
        {
            if (ClickPopupConfirm<StoryCutPopup>())
            {
                return;
            }
            if (m.IsFighting == false)
            {
                return;
            }
            if (_hooked != m)
            {
                Hook(m);
            }
            if (m.IsIntro || m.IsPaused && m.RewardOffer == null)
            {
                return;
            }
            if (m.RewardOffer != null)
            {
                ClaimReward();
                return;
            }
            if (m.Step == BattleStepType.Fight)
            {
                _lastSeconds = m.FightSeconds;
                _prevStep = BattleStepType.Fight;
                return;
            }
            if (_prevStep == BattleStepType.Fight)
            {
                CloseWave(m);
                _prevStep = BattleStepType.Place;
            }
            if (m.Phase == BattlePhaseType.Ended)
            {
                return;
            }
            if (m.CanAct == false || m.IsSpinning || GetSummonCount(m) > 0)
            {
                return;
            }
            if (TryMerge(m) || TryCraft(m) || TryBuy(m) || TrySpin(m) || TryUpgrade(m))
            {
                return;
            }
            if (m.CanStartWave)
            {
                _prevWave = m.WaveIndex;
                _waveHeroes = m.HeroCount;
                MeasureHeroes(m);
                _waveStartCoin = m.Coin;
                _wavePlaceCoin = _placeCoin;
                _waveSpinCost = _spinCost;
                _waveSpins = _spins;
                _waveSpinSpent = _spinSpent;
                _waveShopBuys = _shopBuys;
                _waveShopSpent = _shopSpent;
                _waveUpgradeSpent = _upgradeSpent;
                _lastSeconds = 0d;
                if (m.StartWave())
                {
                    _prevStep = BattleStepType.Fight;
                    ResetPlaceCounters(m);
                }
            }
        }

        private static void MeasureHeroes(BattleManager m)
        {
            var count = 0;
            var ratio = 0d;
            _waveHealers = 0;
            foreach (var u in m.UnitList)
            {
                if (u.IsEnemy || u.IsTemp || u.IsDead || u.CellIndex < 0)
                {
                    continue;
                }
                ++count;
                ratio += u.Health / u.MaxHealth;
                if (u.IsHealer)
                {
                    ++_waveHealers;
                }
            }
            _waveHpRatio = count == 0 ? 0d : ratio / count;
        }

        private static void ResetPlaceCounters(BattleManager m)
        {
            _placeCoin = m.Coin;
            _spinCost = m.SpinCost;
            _spins = 0;
            _spinSpent = 0;
            _shopBuys = 0;
            _shopSpent = 0;
            _upgradeSpent = 0;
        }

        private static void Hook(BattleManager m)
        {
            Unhook();
            _hooked = m;
            m.Ended += HandleEnded;
            _prevStep = BattleStepType.Place;
            _prevWave = m.WaveIndex;
            _lastSeconds = 0d;
            ResetPlaceCounters(m);
        }

        private static void Unhook()
        {
            if (_hooked != null)
            {
                _hooked.Ended -= HandleEnded;
            }
            _hooked = null;
        }

        private static void CloseWave(BattleManager m)
        {
            var win = m.WaveIndex > _prevWave;
            WriteRow(m, win ? "WIN" : "LOSE", win == false && _lastSeconds >= m.FightLimit - 0.5d, _prevWave + 1);
            ResetPlaceCounters(m);
        }

        private static void HandleEnded(bool isClear, int gem)
        {
            var m = _hooked;
            if (m == null)
            {
                return;
            }
            if (_prevStep == BattleStepType.Fight)
            {
                WriteRow(m, isClear ? "WIN" : "LOSE", isClear == false && _lastSeconds >= m.FightLimit - 0.5d, m.WaveIndex + 1);
                _prevStep = BattleStepType.Place;
            }
            _matchDone = true;
            Unhook();
        }

        private static bool TryMerge(BattleManager m)
        {
            var list = m.UnitList;
            for (int i = 0; i < list.Count; ++i)
            {
                var unit = list[i];
                if (unit.IsEnemy || unit.IsDead || unit.IsTemp || unit.CellIndex < 0)
                {
                    continue;
                }
                if (m.CanMerge(unit.Hero) && m.Merge(unit.Hero, unit.CellIndex))
                {
                    return true;
                }
            }
            return false;
        }

        private static bool TryCraft(BattleManager m)
        {
            var list = new List<CraftEntry>(8);
            m.BuildCraftList(list);
            for (int i = 0; i < list.Count; ++i)
            {
                if (list[i].IsReady && m.Craft(list[i].Hero))
                {
                    return true;
                }
            }
            return false;
        }

        private static bool TryBuy(BattleManager m)
        {
            for (int i = 0; i < m.ShopCardList.Count; ++i)
            {
                if (m.CanBuyShop(i) != ShopBuyResult.Ok)
                {
                    continue;
                }
                var price = m.GetShopPrice(m.ShopCardList[i]);
                if (m.BuyShop(i) == ShopBuyResult.Ok)
                {
                    ++_shopBuys;
                    _shopSpent += price;
                    return true;
                }
            }
            return false;
        }

        private static bool TrySpin(BattleManager m)
        {
            if (m.CanSpin == false)
            {
                return false;
            }
            var before = m.Coin;
            m.BeginSpin();
            _spinSpent += before - m.Coin;
            m.CompleteSpin();
            ++_spins;
            return true;
        }

        private static bool TryUpgrade(BattleManager m)
        {
            var list = GameRoot.Instance.UpgradeDataContainer.AllValueList;
            UpgradeData best = null;
            var bestCost = int.MaxValue;
            for (int i = 0; i < list.Count; ++i)
            {
                var cost = m.GetUpgradeCost(list[i]);
                if (m.GetUpgradeLevel(list[i].Id) < list[i].MaxLevel && cost <= m.Coin && cost < bestCost)
                {
                    best = list[i];
                    bestCost = cost;
                }
            }
            if (m.IsLuckMax == false && m.LuckCost <= m.Coin && m.LuckCost < bestCost)
            {
                var luckCost = m.LuckCost;
                if (m.UpgradeLuck())
                {
                    _upgradeSpent += luckCost;
                    return true;
                }
            }
            if (best != null && m.Upgrade(best))
            {
                _upgradeSpent += bestCost;
                return true;
            }
            return false;
        }

        private static int GetSummonCount(BattleManager m)
        {
            return ((ICollection)typeof(BattleManager).GetField("_summonList", Private).GetValue(m)).Count;
        }

        private static void ClaimReward()
        {
            var popup = Object.FindFirstObjectByType<RewardPopup>();
            if (popup == null)
            {
                return;
            }
            var tileList = (IList)typeof(RewardPopup).GetField("_tileList", Private).GetValue(popup);
            if (tileList.Count > 0)
            {
                typeof(RewardPopup).GetMethod("HandleHeroClicked", Private).Invoke(popup, new object[] { tileList[0] });
            }
        }

        private static bool ClickPopupConfirm<T>() where T : Component
        {
            var popup = Object.FindFirstObjectByType<T>();
            if (popup == null || popup.gameObject.activeInHierarchy == false)
            {
                return false;
            }
            var buttons = popup.GetComponentsInChildren<Button>(false);
            for (int i = 0; i < buttons.Length; ++i)
            {
                if (buttons[i].name == "ConfirmButton" && buttons[i].interactable)
                {
                    buttons[i].onClick.Invoke();
                    return true;
                }
            }
            return false;
        }

        private static void WriteRow(BattleManager m, string result, bool timeLoss, int wave)
        {
            var inv = CultureInfo.InvariantCulture;
            var line = new StringBuilder(128);
            line.Append(_runIndex).Append(',');
            line.Append(m.StageNumber).Append(',');
            line.Append(wave).Append(',');
            line.Append(result).Append(',');
            line.Append(_lastSeconds.ToString("0.0", inv)).Append(',');
            line.Append(timeLoss ? 1 : 0).Append(',');
            line.Append(_waveHeroes).Append(',');
            line.Append(_wavePlaceCoin).Append(',');
            line.Append(_waveStartCoin).Append(',');
            line.Append(m.Coin - _waveStartCoin).Append(',');
            line.Append(_waveSpinCost).Append(',');
            line.Append(_waveSpins).Append(',');
            line.Append(_waveSpinSpent).Append(',');
            line.Append(_waveShopBuys).Append(',');
            line.Append(_waveShopSpent).Append(',');
            line.Append(_waveUpgradeSpent).Append(',');
            line.Append(_timeScale.ToString("0.#", inv)).Append(',');
            line.Append(_waveHpRatio.ToString("0.00", inv)).Append(',');
            line.Append(_waveHealers).Append(',');
            line.Append(Mathf.Max(0, _waveHeroes - m.HeroCount));
            File.AppendAllText(_csvPath, line + "\n", new UTF8Encoding(false));
            _lastProgressTime = EditorApplication.timeSinceStartup;
        }
    }
}
