using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using UnityEngine;

// This store is local to the Windows user. It never participates in the LAN handshake.
internal static class PilotStore {
    [Serializable] internal sealed class SortieRecord {
        public string when;
        public int score,kills,assists,returns,medals;
        public float duration;
    }
    [Serializable] internal sealed class Career {
        public SortieRecord[] recent=new SortieRecord[0];
        public int sorties,totalKills,totalAssists,totalReturns;
        public int bestScore,bestKills,bestAssists;
        public int lowFuelLandings,blackSmokeReturns,swimReturns;
    }
    [Serializable] internal sealed class Profile {
        public string name,salt,verifier;
        public int portrait;
        public bool briefed;
        public Career career;
    }
    internal static Profile Current { get; private set; }
    internal static string Preference(string key)=>Current==null?"Jet."+key:"Jet."+Current.salt+"."+key;
    internal const string GuestGuideKey="Jet.GuideSeen";
    internal static bool GuestBriefed=>PlayerPrefs.GetInt(GuestGuideKey,0)!=0;
    internal static bool CompleteGuest(){
        try{PlayerPrefs.SetInt(GuestGuideKey,1);PlayerPrefs.Save();return true;}
        catch{return false;}
    }
    internal static void SignOut(){Current=null;}
    internal static Career EnsureCareer(){
        if(Current==null)return null;
        if(Current.career==null)Current.career=new Career();
        return Current.career;
    }
    internal static bool SaveCurrent(){
        if(Current==null)return false;
        try{Store(FileFor(Current.name),Current,true);return true;}catch{return false;}
    }
    internal static Career RecordSortie(SortieRecord record){
        var c=EnsureCareer();if(c==null||record==null)return null;
        var recent=new SortieRecord[System.Math.Min(10,(c.recent==null?0:c.recent.Length)+1)];
        recent[0]=record;
        if(c.recent!=null)for(int i=0;i<recent.Length-1;i++)recent[i+1]=c.recent[i];
        c.recent=recent;
        c.sorties++;c.totalKills+=record.kills;c.totalAssists+=record.assists;c.totalReturns+=record.returns;
        c.bestScore=System.Math.Max(c.bestScore,record.score);
        c.bestKills=System.Math.Max(c.bestKills,record.kills);
        c.bestAssists=System.Math.Max(c.bestAssists,record.assists);
        if((record.medals&1)!=0)c.lowFuelLandings++;
        if((record.medals&2)!=0)c.blackSmokeReturns++;
        if((record.medals&4)!=0)c.swimReturns++;
        SaveCurrent();return c;
    }
    static string Root=>Path.Combine(Application.persistentDataPath,"Pilots");
    #if JET_QA
    internal static string TestFolder;
    #endif
    static string FileFor(string name){
        string root=Root;
        #if JET_QA
        if(!string.IsNullOrEmpty(TestFolder))root=TestFolder;
        #endif
        string token=BitConverter.ToString(Encoding.UTF8.GetBytes(name.ToUpperInvariant())).Replace("-","");
        return Path.Combine(root,"pilot-"+token+".json");
    }
    static void Store(string path,Profile data,bool replace){
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        string tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        try{
            File.WriteAllText(tmp,JsonUtility.ToJson(data),Encoding.UTF8);
            if(replace)File.Replace(tmp,path,null);else File.Move(tmp,path);
        }finally{if(File.Exists(tmp))File.Delete(tmp);}
    }
    internal static bool Complete(){
        var p=Current;
        if(p==null||p.briefed)return true;
        try{p.briefed=true;Store(FileFor(p.name),p,true);return true;}
        catch(Exception){p.briefed=false;return false;}
    }
    // Native Windows PBKDF2-HMAC-SHA256. Input bytes and temporary key stay out of the serialized profile.
    [DllImport("bcrypt.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
    static extern int BCryptOpenAlgorithmProvider(out IntPtr handle,string algorithm,string provider,uint flags);
    [DllImport("bcrypt.dll",ExactSpelling=true)]
    static extern int BCryptDeriveKeyPBKDF2(IntPtr handle,byte[] password,int n,byte[] salt,int size,ulong iterations,[Out] byte[] output,int length,uint flags);
    [DllImport("bcrypt.dll",ExactSpelling=true)]
    static extern int BCryptCloseAlgorithmProvider(IntPtr handle,uint flags);
    static byte[] Derive(string pass,byte[] salt){
        byte[] key=new byte[32],input=Encoding.UTF8.GetBytes(pass);
        IntPtr handle=IntPtr.Zero;
        try{
            if(BCryptOpenAlgorithmProvider(out handle,"SHA256",null,8)!=0 ||
               BCryptDeriveKeyPBKDF2(handle,input,input.Length,salt,salt.Length,600000,key,key.Length,0)!=0)
                throw new CryptographicException();
            return key;
        }finally{
            Array.Clear(input,0,input.Length);
            if(handle!=IntPtr.Zero)BCryptCloseAlgorithmProvider(handle,0);
        }
    }
    internal static async Task<string> Enter(bool create,string name,string pass,int portrait){
        const string denied="账号或密码不正确";
        try{
            name=name.Trim().Normalize(NormalizationForm.FormC);
            if(name.Length<2 || name.Length>12)return "账号长度为 2 至 12 个字符";
            foreach(char c in name)if(!char.IsLetterOrDigit(c) && c!='_' && c!='-')return "账号可用中英文、数字、下划线和短横线";
            if(string.IsNullOrWhiteSpace(pass)||pass.Length<8||pass.Length>64)return "密码长度为 8 至 64 个字符";
            var file=FileFor(name);
            if(create && File.Exists(file))return "此账号已在本机注册";
            if(!create && !File.Exists(file))return denied;
            byte[] salt=new byte[16];Profile profile;
            if(create){
                using(var rng=RandomNumberGenerator.Create())rng.GetBytes(salt);
                profile=new Profile{name=name,portrait=portrait,salt=Convert.ToBase64String(salt)};
            }else{
                profile=JsonUtility.FromJson<Profile>(File.ReadAllText(file));
                if(profile==null || !string.Equals(profile.name,name,StringComparison.OrdinalIgnoreCase))return denied;
                salt=Convert.FromBase64String(profile.salt);
                if(salt.Length!=16)return denied;
            }
            byte[] result=await Task.Run(()=>Derive(pass,salt));
            try{
                if(create){
                    profile.verifier=Convert.ToBase64String(result);
                    Store(file,profile,false);
                }else{
                    byte[] expected=Convert.FromBase64String(profile.verifier);
                    if(expected.Length!=result.Length)return denied;
                    int diff=0;for(int i=0;i<result.Length;i++)diff|=result[i]^expected[i];
                    if(diff!=0)return denied;
                }
                Current=profile;
                return "";
            }finally{Array.Clear(result,0,result.Length);}
        }catch(Exception){return "无法读写本机账号，请检查存储权限";}
    }
}
