using UnityEngine;
using System.Collections.Generic;

public sealed partial class CasinoPrototype
{
    sealed class DroppedCoin
    {
        public Transform body;
        public Vector3 origin, landing;
        public float elapsed, flight, height, speed, spin;
        public bool attracted;
    }
    readonly List<DroppedCoin> droppedCoins=new List<DroppedCoin>();
    CasinoCoinSettings coinSettings;
    CasinoCoinSettings CoinSettings
    {
        get
        {
            if(!coinSettings)coinSettings=Resources.Load<CasinoCoinSettings>("CasinoCoinSettings");
            if(!coinSettings)coinSettings=ScriptableObject.CreateInstance<CasinoCoinSettings>();
            return coinSettings;
        }
    }
    void DropEnemyCoins(Kind kind,Vector3 position)
    {
        var settings=CoinSettings;
        int amount=settings.RollAmount((int)kind,Random.value);
        for(int i=0;i<amount;i++)
        {
            Vector2 scatter=Random.insideUnitCircle*settings.scatterRadius;
            Vector3 target=position+new Vector3(scatter.x,0,scatter.y);
            target=dungeon!=null?dungeon.Clamp(target):Clamp(target);
            target=CasinoRoomCollision.Move(position,target,.15f);
            target.y=.16f;
            var root=new GameObject("Dropped Gold - 1").transform;
            root.SetParent(actors,false);root.position=position+Vector3.up*.6f;
            if(settings.coinPrefab)Instantiate(settings.coinPrefab,root,false);
            else
            {
                var face=Shape(PrimitiveType.Cylinder,"Gold Coin",Vector3.zero,new Vector3(.38f,.045f,.38f),Gold,root);
                face.localRotation=Quaternion.Euler(90,0,0);
                var stamp=Shape(PrimitiveType.Cylinder,"Coin Inset",new Vector3(0,0,-.05f),
                    new Vector3(.25f,.006f,.25f),new Color(1,.88f,.42f),root);
                stamp.localRotation=Quaternion.Euler(90,0,0);
            }
            droppedCoins.Add(new DroppedCoin{body=root,origin=root.position,landing=target,
                flight=Mathf.Max(.1f,settings.flightSeconds)*Random.Range(.8f,1.25f),
                height=settings.arcHeight*Random.Range(.7f,1.2f),spin=Random.Range(0,360)});
        }
    }
    void TickDroppedCoins(float dt)
    {
        if(!cat||droppedCoins.Count==0)return;
        var settings=CoinSettings;
        bool canCollect=phase==Phase.Fight||phase==Phase.Explore||phase==Phase.Clear||phase==Phase.Reels;
        Vector3 player=cat.position+Vector3.up*.55f;
        for(int i=droppedCoins.Count-1;i>=0;i--)
        {
            var coin=droppedCoins[i];
            if(!coin.body){droppedCoins.RemoveAt(i);continue;}
            coin.elapsed+=dt;
            if(coin.elapsed<coin.flight)
            {
                float t=coin.elapsed/coin.flight;
                coin.body.position=Vector3.Lerp(coin.origin,coin.landing,t)+Vector3.up*(4*coin.height*t*(1-t));
                coin.body.rotation=Quaternion.Euler(0,coin.spin+coin.elapsed*540,0);
                continue;
            }
            if(!coin.attracted)
            {
                coin.body.position=coin.landing;
                coin.body.rotation=Quaternion.Euler(65,coin.spin,0);
                Vector3 delta=cat.position-coin.landing;delta.y=0;
                if(canCollect&&delta.sqrMagnitude<=settings.magnetRadius*settings.magnetRadius)
                    coin.attracted=true;
            }
            if(!coin.attracted||!canCollect)continue;
            coin.speed=Mathf.Min(settings.maximumMagnetSpeed,coin.speed+settings.magnetAcceleration*dt);
            coin.body.position=Vector3.MoveTowards(coin.body.position,player,coin.speed*dt);
            coin.body.Rotate(0,720*dt,0,Space.World);
            if(Vector3.Distance(coin.body.position,player)>settings.collectDistance)continue;
            gold=(int)System.Math.Min(int.MaxValue,(long)gold+1);
            if(combatHud)combatHud.Gold(gold,true);
            Destroy(coin.body.gameObject);droppedCoins.RemoveAt(i);
        }
    }
    void ResetDroppedCoins()
    {
        foreach(var coin in droppedCoins)if(coin.body)Destroy(coin.body.gameObject);
        droppedCoins.Clear();
    }
}
