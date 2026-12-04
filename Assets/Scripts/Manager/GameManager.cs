using System;
using System.Collections.Generic;
using UnityEngine;
using Game.Battle;
using Game.UIFramework;

namespace Game.Core
{
    public class GameManager : MonoSingleton<GameManager>
    {
        private List<BaseManager> _managerList = new List<BaseManager>(4);
        private List<IGameUpdate> _updatableList = new List<IGameUpdate>(4);

        public bool IsBootstrapped { get; private set; }
        public SaveManager SaveMgr { get; private set; }
        public BattleManager BattleMgr { get; private set; }

        public void Bootstrap()
        {
            if (IsBootstrapped)
            {
                return;
            }

            SaveMgr = Register(new SaveManager());
            BattleMgr = Register(new BattleManager());
            IsBootstrapped = true;
        }

        private T Register<T>(T manager) where T : BaseManager
        {
            manager.Initialize();
            _managerList.Add(manager);
            if (manager is IGameUpdate updatable)
            {
                _updatableList.Add(updatable);
            }
            return manager;
        }

        private void Update()
        {
            if (IsBootstrapped == false)
            {
                return;
            }

            var deltaTime = Math.Min(Time.deltaTime, GameRoot.Instance.BattleConfigDataContainer.Data.MaxDeltaTime);
            for(int i = 0; i < _updatableList.Count; ++i)
            {
                _updatableList[i].OnUpdate(deltaTime);
            }
        }
    }
}
