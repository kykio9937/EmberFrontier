using MedusaHorror.Core;
using UnityEngine;

namespace MedusaHorror.Gameplay
{
    /// <summary>已购车票与车程进度持久化；检查点停在站台，继续时凭票上车。</summary>
    public static class TransitJourney
    {
        public const int TicketPrice = 200;
        /// <summary>按目的地定价。Station 指中转站，City 指荒原堡垒，两条返程的费用不同。</summary>
        public static int Price(string destination)=>destination==CampaignRoute.Station?0:TicketPrice;
        public static bool ValidDestination(string destination)=>destination==CampaignRoute.Station||destination=="W4_NeonStreet"||destination=="W5_AlienGate"||destination==CampaignRoute.City;
        public static bool HasTicket=>ValidDestination(SaveSystem.Data.trainDestination);
        public static string Destination=>SaveSystem.Data.trainDestination;
        public static bool CanDepart(string destination,out string reason)
        {
            reason="";
            if(!ValidDestination(destination)){reason="请选择有效目的地";return false;}
            bool skyport=UnityEngine.SceneManagement.SceneManager.GetActiveScene().name=="W4_NeonStreet";
            if((!skyport&&destination==CampaignRoute.Station)||(skyport&&destination=="W4_NeonStreet")){reason="本站无需购票";return false;}
            if(destination==CampaignRoute.Station)return true;
            if(destination!=CampaignRoute.City&&Progression.Level<CampaignRoute.StationLevel){reason="远行需要达到20级";return false;}
            if(destination==CampaignRoute.City)return true;
            return CampaignRoute.CanTravel(CampaignRoute.Station,destination,out reason);
        }
        /// <summary>已有有效车票时拒绝再次扣款。fare 保留旧调用签名，实付金额由 Price 计算。</summary>
        public static bool Purchase(string destination,int fare)
        {
            if(HasTicket||!CanDepart(destination,out var reason))return false;
            int price=Price(destination);
            if(!Wallet.CanAfford(price))return false;
            var data=SaveSystem.Data;
            data.trainDestination=destination;data.trainFare=price;data.trainRelayInspected=false;data.trainRelayRestored=false;
            if(price>0&&!Wallet.Spend(price)){Clear();return false;}
            SaveSystem.Save();
            if (AudioDirector.Instance) AudioDirector.Instance.Play(SfxId.Ticket, .66f);
            return true;
        }
        /// <summary>先取出票时的实付金额再清票。重复取消返回零，避免重复退款。</summary>
        public static int Cancel()
        {
            if(!HasTicket)return 0;
            int refund=Mathf.Max(0,SaveSystem.Data.trainFare);Clear();
            if(refund>0)Wallet.Add(refund);else SaveSystem.Save();return refund;
        }
        static void Clear()
        {
            var data=SaveSystem.Data;data.trainDestination="";data.trainFare=0;data.trainRelayInspected=false;data.trainRelayRestored=false;
        }
        /// <summary>仅在载入场景与票面目的地相符时结算，其他场景不能消耗这张票。</summary>
        public static bool CompleteArrival(string scene)
        {
            if(!HasTicket||Destination!=scene)return false;
            SaveSystem.Data.lastTrainArrival=scene;SaveSystem.Data.trainTrips++;Clear();SaveSystem.Save();return true;
        }
    }
}
