using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using UnityEngine;

namespace Game.Core
{
    public class SaveData
    {
        public int Gem;
        public int OpenStageId = 1;
        public Dictionary<int, int> StageIdBestWaveDict = new Dictionary<int, int>(4);
    }

    public class SaveManager : BaseManager
    {
        private SaveData _data;

        public event Action Changed;

        public int Gem => _data.Gem;
        public int OpenStageId => _data.OpenStageId;

        private static string FilePath => Path.Combine(Application.persistentDataPath, "save.json");

        public int GetBestWave(int stageId)
        {
            return _data.StageIdBestWaveDict.TryGetValue(stageId, out var wave) ? wave : 0;
        }

        public void RecordWave(int stageId, int wave)
        {
            if (wave <= GetBestWave(stageId))
            {
                return;
            }
            _data.StageIdBestWaveDict[stageId] = wave;
            Save();
        }

        public void RecordClear(int stageId, int waveCount, int gem, int nextStageId)
        {
            _data.Gem += gem;
            _data.StageIdBestWaveDict[stageId] = waveCount;
            _data.OpenStageId = Math.Max(_data.OpenStageId, nextStageId);
            Save();
        }

        public void Reset()
        {
            _data = new SaveData();
            Save();
        }

        protected override void OnInitialize()
        {
            _data = File.Exists(FilePath) ? JsonConvert.DeserializeObject<SaveData>(File.ReadAllText(FilePath)) : new SaveData();
        }

        private void Save()
        {
            File.WriteAllText(FilePath, JsonConvert.SerializeObject(_data));
            Changed?.Invoke();
        }
    }
}
