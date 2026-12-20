using UnityEngine;

public static class RewardPayout
{
    public static void Pay(int money, int resources)
    {
        money = Mathf.Max(0, money);
        resources = Mathf.Max(0, resources);

        if (money == 0 && resources == 0)
            return;

        PlayerWallet wallet = Object.FindFirstObjectByType<PlayerWallet>(FindObjectsInactive.Include);

        if (wallet != null)
        {
            wallet.Add(money, resources);

            ProgressSaver saver = Object.FindFirstObjectByType<ProgressSaver>(FindObjectsInactive.Include);
            if (saver != null)
                saver.SaveNow();

            return;
        }

        if (!SaveStore.TryLoad(out SaveData data))
            data = new SaveData();

        data.Money += money;
        data.Resources += resources;
        SaveStore.Save(data);
    }
}
