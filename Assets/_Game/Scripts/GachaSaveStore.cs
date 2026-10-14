using System;
using System.IO;
using System.Text;
using UnityEngine;

public class GachaSaveStore
{
    private readonly string path;
    public string SavePath => path;

    public GachaSaveStore(string path)
    {
        this.path = path;
    }

    public GachaSaveData LoadOrCreate(int startingCurrency)
    {
        if (!File.Exists(path) && !File.Exists(path + ".bak"))
        {
            GachaSaveData fresh = new GachaSaveData { currency = startingCurrency, currencyUnit = 1 };
            Save(fresh);
            return fresh;
        }

        try { return Read(path); }
        catch (Exception originalError)
        {
            if (!File.Exists(path + ".bak"))
                throw new IOException("저장 데이터를 읽을 수 없습니다. 원본 파일은 유지됩니다.", originalError);
            GachaSaveData backup = Read(path + ".bak");
            Debug.LogWarning("뽑기 저장 파일을 읽지 못해 이전 백업을 불러왔습니다.");
            return backup;
        }
    }

    private GachaSaveData Read(string file)
    {
        GachaSaveData data = JsonUtility.FromJson<GachaSaveData>(File.ReadAllText(file));
        GachaService.ValidateState(data);
        // 한 번만 변환하고 저장합니다. 기존 100재화 = 몬스터볼 1개입니다.
        if (GachaService.MigrateMonsterBalls(data)) Save(data);
        return data;
    }

    public void Save(GachaSaveData data)
    {
        GachaService.ValidateState(data);
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        string temp = path + ".tmp";
        File.WriteAllText(temp, JsonUtility.ToJson(data, true), new UTF8Encoding(false));

        // 임시 파일을 먼저 완성하고 기존 저장을 교체합니다.
        if (File.Exists(path))
            File.Replace(temp, path, path + ".bak");
        else
            File.Move(temp, path);
    }
}
