// SyncReplay: chạy lại một trận từ log thao tác MongoDB (Action/Move từng frame, KHÔNG có seed) và xuất log 53 cột.
// Người chơi vào bằng NÚT qua PlayerInputSystem thật (nên có hỗ trợ đập), bot vào bằng ý định đã ghi.
// Cấu hình phải đúng như game: multiplier_reality 2.0, spike assist bật, attack_serve.maxC 860, không slow-mo.
// Hai chỗ core rút ngẫu nhiên (số frame chờ sau mỗi điểm 30..60, vỡ thể lực khi đỡ) được DÒ bằng beam search
// sao cho Action/Move mô phỏng khớp log. Tỉ số thật KHÔNG dùng khi dò, để dành làm phép kiểm độc lập.
// Build: Headless/tools/build_sync_replay.bat (cần build target ReplayRunner trước). Chạy cả bộ: tools/sync_replay.py
#include <array>
#include <cmath>
// Chay lai tran tu log thao tac (dinh dang MongoDB): nguoi choi vao bang NUT (PlayerInputSystem that, co ho tro dap),
// bot vao bang y dinh ghi san. Khong co seed: do tim thoi gian cho sau moi diem va ket qua "vo do" sao cho khop log.
#include "Config/Match/DatasetLogConfig.h"
#include "Config/Match/RunMode.h"
#include "Replay/ReplayFile.h"
#include "Simulation/SimulationRuntime.h"
#include "System/DatasetLogger.h"
#include "Gameplay/FinalIntent.h"
#include "Constants/BallGameplayConstants.h"
#include <cstdio>
#include <cstdlib>
#include <cstring>
#include <cmath>
#include <algorithm>
#include <chrono>
#include <string>
#include <vector>
using namespace Replay;
static ReplayFile F; static float PS[4], BS[4];
static unsigned SEED_HI=0, SEED_LO=0;
static double T0; static double now(){return std::chrono::duration<double>(std::chrono::steady_clock::now().time_since_epoch()).count();}
struct Src final: ReplayIntentSource{
  long long t=0; ComponentStorage* s=nullptr; IntentStorage* is=nullptr;
  bool ShadowBot(int) const override{return false;} void OnBotDecided(int,float,int) override{}
  bool IntentFor(int e,float& mx,int& fi) override{
    mx=0;fi=0; if(e!=GameConfig::OPPONENT_1) return false; const FrameInput* f=F.At(t+1); if(!f) return false;
    fi=f->bot.finalIntent; float v=SystemConfig::SPEED*s->GetEffectiveCharacterSpeedStat(GameConfig::OPPONENT_1)/SystemConfig::BASE_SPEED_STAT;
    mx=f->bot.move==MoveDir::Left?-v:f->bot.move==MoveDir::Right?v:0;
    // core dang tu dua bot ve vi tri dung: giu buoc cua core (buoc cuoi la buoc le, log khong ghi)
    if(const auto* w=is->GetCharacterIntentPool().get(GameConfig::OPPONENT_1)) if(w->moveX*mx>0&&std::fabs(w->moveX)<std::fabs(mx)) mx=w->moveX;
    return mx!=0||fi!=0; }
} src;
static uint32_t Mask(const FrameInput* f){ if(!f) return 0; uint32_t m=f->player.move==MoveDir::Left?1:f->player.move==MoveDir::Right?2:0;
  switch((FinalIntent)f->player.finalIntent){case FinalIntent::Jump:m|=512;break;case FinalIntent::Spike:m|=4;break;case FinalIntent::Bump:case FinalIntent::PrepareAttackServe:m|=8;break;case FinalIntent::Set:m|=16;break;case FinalIntent::Serve:m|=32;break;case FinalIntent::SpikeLight:m|=64;break;case FinalIntent::SpikeMedium:m|=128;break;case FinalIntent::SpikeStrong:m|=256;break;case FinalIntent::Slide:m|=1024;break;default:;} return m;}
struct Res{ double cost=0; int bad=0,acts=0,actBad=0; int next=0; /*31=cho,2=vo do,0=het*/ long long tick=0; long long f1=-1; int l=0,r=0,el=0,er=0; float px=0,ox=0; std::vector<long long> pts; std::vector<int> scoreAt; };
static SimulationRuntime* rt; static long long LAST; static long long RUNS=0; static int WLO=30,WHI=60,SLOW=0,GUARD=0; // GUARD: 0 = do vo the luc, 1 = co rut tham la vo luon, 2 = khong bao gio vo
static FILE* dump=nullptr; static DatasetLogger* logger=nullptr;
static bool serveLike(int a){return a==(int)FinalIntent::Serve||a==(int)FinalIntent::PrepareAttackServe||a==(int)FinalIntent::LaunchAttackServe;}
static Res Run(const std::vector<int>& ch,long long tail){
  ++RUNS; Res R; rt->Reset(); rt->SetCharacterStats(GameConfig::PLAYER,PS[0],PS[1],PS[2],PS[3]); for(int e:{1,2,4,5}) rt->SetCharacterStats(e,100,100,100,100); rt->SetCharacterStats(GameConfig::OPPONENT_1,BS[0],BS[1],BS[2],BS[3]);
  auto* cs=rt->GetStorageForRender(); src.s=cs; auto* is=const_cast<IntentStorage*>(&rt->GetIntentStorage()); src.is=is; size_t k=0; int walk=0,psf=0; rt->SetInput(0,0,0);
  auto* b=cs->GetBallGameplayStatePool().get(DEFAULT_MATCH); auto* m=cs->GetMatchGamePlayStatePool().get(DEFAULT_MATCH);
  if(logger) rt->SetPreApplyHook([&](uint64_t t){logger->LogFrame(t,1000.f/60);});
  bool ended=false;
  for(long long t=0;t<=LAST+tail;++t){
    const FrameInput* f=F.At(t+1); uint32_t mk=Mask(f); src.t=t; int sf0=b->stateFrame; int serving=(int)m->servingTeam; bool fin=m->finished;
    if(sf0==0){ const float px=cs->GetCharacterPositionPool().get(0)->position.x, dx=970.f-px, v=SystemConfig::SPEED*cs->GetEffectiveCharacterSpeedStat(0)/SystemConfig::BASE_SPEED_STAT;
      if(psf!=0) walk=(serving==1&&std::fabs(dx)>.01f&&std::fabs(dx)<=v*24)?24:0;
      if(walk>0){ if(std::fabs(dx)<=.01f) walk=0; else { if((mk&3)==(dx<0?1u:2u)) mk&=~3u; walk=std::fabs(dx)<=v?0:walk-1; } } } else walk=0;
    psf=sf0;
    unsigned want=SEED_HI; bool guard=k<ch.size()&&ch[k]>=100; if(guard&&ch[k]==101) want=SEED_LO; // chi co hieu luc neu tick nay co rut tham vo do
    // vo do: thu voi HI truoc; quyet dinh nam o tick nay hay khong thi chi biet sau khi chay -> dung co che danh dau tick
    static std::vector<long long> gt; (void)gt;
    unsigned use=GUARD==1?SEED_LO:SEED_HI; if(guard&&(ch[k]-100)/2==t) use=((ch[k]-100)%2)?SEED_LO:SEED_HI; (void)want;
    std::srand(use); int first=std::rand(); std::srand(use);
    rt->SetInput(0,mk,(mk&2?1.f:0.f)-(mk&1?1.f:0.f)); rt->Update(1.f/60);
    bool drew=std::rand()!=first; if(!SLOW&&cs->GetSlowMoFramesRemaining()>0) cs->TriggerSlowMotion(0); int sf=b->stateFrame; bool landed=sf>FrameFlyUntilReset&&sf0<=0;
    if(landed) R.pts.push_back(t);
    // so voi log
    if(t<=LAST){ const auto* pi=is->GetCharacterIntentPool().get(GameConfig::PLAYER); int a=pi?(int)pi->finalIntent:0; float mx=pi?pi->moveX:0; int mv=mx<-.1f?1:mx>.1f?2:0; int ra=f?f->player.finalIntent:0, rm=f?(int)f->player.move:0;
      const auto* oi=is->GetCharacterIntentPool().get(GameConfig::OPPONENT_1); float ox=oi?oi->moveX:0; int om=ox<-.1f?1:ox>.1f?2:0, rom=f?(int)f->bot.move:0; int rb=f?f->bot.finalIntent:0;
      if(ra) ++R.acts; double c=0; if(a!=ra){c+= (ra&&ra!=5)?6:1; if(ra&&ra!=5) ++R.actBad;} if(mv!=rm) c+=.5; if(om!=rom) c+=.5;
      if(rb==(int)FinalIntent::Serve&&!(sf0==0&&serving==1)) c+=40; if(serveLike(ra)&&!(sf0==0&&serving==0)) c+= ra==(int)FinalIntent::PrepareAttackServe?4:40;
      if(rb==(int)FinalIntent::Jump||rb>=9||rb==2){ const auto* st=cs->GetCharacterActionStatePool().get(GameConfig::OPPONENT_1); (void)st; }
      if(c>0&&dump){auto* bp=cs->GetBallPositionPool().get(7);auto* p=cs->GetCharacterPositionPool().get(0);auto* o=cs->GetCharacterPositionPool().get(3);std::printf("  F%lld c%.1f P log %s/%d sim %s/%d(%.1f) | B log %s/%d sim %s/%d | sf %d->%d giao %d bong %.0f,%.0f vx? P %.0f,%.0f B %.0f,%.0f ti so %d-%d\n",t+1,c,IntentName(ra),rm,IntentName(a),mv,mx,IntentName(rb),rom,IntentName(oi?(int)oi->finalIntent:0),om,sf0,sf,serving,bp->position.x,bp->position.y,p->position.x,p->position.y,o->position.x,o->position.y,(int)m->leftScore,(int)m->rightScore);} if(c>0){++R.bad; if(R.f1<0)R.f1=t+1;} R.cost+=c; if(fin) R.cost+=1; }
    if(dump){ auto* bp=cs->GetBallPositionPool().get(GameConfig::BALL); auto* p=cs->GetCharacterPositionPool().get(0); auto* o=cs->GetCharacterPositionPool().get(3); const auto* pi=is->GetCharacterIntentPool().get(0);
      std::fprintf(dump,"%lld,%.3f,%.3f,%.3f,%.3f,%.3f,%.3f,%d,%d,%d,%d,%d\n",t+1,bp->position.x,bp->position.y,p->position.x,p->position.y,o->position.x,o->position.y,(int)m->leftScore,(int)m->rightScore,sf,pi?(int)pi->finalIntent:0,f?f->player.finalIntent:0); }
    if(t==LAST){R.el=m->leftScore;R.er=m->rightScore;}
    if(landed){ if(k<ch.size()){ if(ch[k]>=100){R.cost+=1e6;} b->stateFrame=FrameFlyUntilReset+ch[k++]; } else {R.next=31;R.tick=t;ended=true;break;} }
    else if(GUARD==0&&drew&&cs->GetLastBallAction()==ActionState::Bump){ if(k<ch.size()&&ch[k]>=100&&(ch[k]-100)/2==t) ++k; else if(k>=ch.size()){R.next=2;R.tick=t;ended=true;break;} }
    if(m->finished&&t>LAST) break; }
  R.px=cs->GetCharacterPositionPool().get(0)->position.x; R.ox=cs->GetCharacterPositionPool().get(3)->position.x; R.l=m->leftScore;R.r=m->rightScore; if(!ended) R.tick=LAST+1; rt->SetPreApplyHook(nullptr); return R; }
static const char* arg(int c,char**v,const char* n,const char* d){for(int i=1;i+1<c;++i)if(!strcmp(v[i],n))return v[i+1];return d;}
int main(int c,char**v){
  std::string err; if(!LoadReplayFile(arg(c,v,"--in",""),F,err)){printf("loi %s\n",err.c_str());return 2;} LAST=F.LastFrame()-1; for(int i=0;i<4;++i){PS[i]=F.header.playerStats[i];BS[i]=F.header.botStats[i];} for(auto pr:{std::pair<const char*,float*>{"--ps",PS},{"--bs",BS}}){const char* q=arg(c,v,pr.first,""); if(*q) sscanf(q,"%f,%f,%f,%f",pr.second,pr.second+1,pr.second+2,pr.second+3);}
  auto scan=[&](bool hi){for(unsigned s=1;s<200000000;++s){unsigned x=s;bool ok=true;for(int i=0;i<3&&ok;++i){x=x*214013u+2531011u;int r=((x>>16)&0x7fff)%10000;ok=hi?r>=9850:r<150;}if(ok)return s;}return 1u;}; SEED_HI=scan(true);SEED_LO=scan(false);
  auto& mode=RunMode::Get(); mode.replay=&src; mode.mlLeftEntity=-1;mode.mlAgentEntity=-1; std::string pid=F.header.playerId.empty()?"P":F.header.playerId; mode.playerId=pid.c_str();mode.opponentId="BOT";
  SystemConfig::SetMultiplierReality((float)atof(arg(c,v,"--reality","2"))); SystemConfig::g_enableSpikeAssist=atoi(arg(c,v,"--assist","1"))!=0; SystemConfig::g_attackServeConfig.maxC=(float)atof(arg(c,v,"--maxc","860"));
  static SimulationRuntime R0; rt=&R0; rt->Initialize(nullptr); GUARD=atoi(arg(c,v,"--guard","0"));SLOW=atoi(arg(c,v,"--slow","0"));WLO=atoi(arg(c,v,"--wlo","30"));WHI=atoi(arg(c,v,"--whi","60")); printf("reality sau init %.2f maxc %.1f\n",SystemConfig::GetMultiplierReality(),SystemConfig::g_attackServeConfig.maxC); SystemConfig::SetMultiplierReality((float)atof(arg(c,v,"--reality","2"))); int BEAM=atoi(arg(c,v,"--beam","24")); double limit=atof(arg(c,v,"--time","50")); T0=now();
  struct N{std::vector<int> ch;Res r;}; std::vector<N> beam{{{},Run({},0)}}; Res first=beam[0].r; std::vector<N> done; 
  printf("pha_dau: tick %lld bad %d act %d actbad %d cost %.1f ti_so_sau %d-%d next %d\n",first.tick,first.bad,first.acts,first.actBad,first.cost,first.l,first.r,first.next);
  if(!atoi(arg(c,v,"--search","1"))) return 0; if(*arg(c,v,"--force","")) limit=0;
  while(!beam.empty()&&now()-T0<limit){ std::vector<N> nx; for(auto&n:beam){ if(!n.r.next||n.r.tick>=LAST){done.push_back(n);continue;} std::vector<int> op; if(n.r.next==31) for(int w=WLO;w<=WHI;++w)op.push_back(w); else {op={100+(int)(2*n.r.tick),101+(int)(2*n.r.tick)};}
      for(int o:op){N q;q.ch=n.ch;q.ch.push_back(o);q.r=Run(q.ch,0);nx.push_back(std::move(q));} }
    // so cong bang: chi phi trung binh tren tick da di (nhanh dai hon khong bi thiet)
    std::sort(nx.begin(),nx.end(),[](const N&a,const N&b){double x=a.r.cost/(a.r.tick+200.),y=b.r.cost/(b.r.tick+200.);return x<y;}); std::vector<N> kp; std::vector<std::array<double,6>> seen; for(auto&n:nx){ std::array<double,6> key{(double)n.r.tick,n.r.cost,std::round(n.r.px),std::round(n.r.ox),(double)n.r.l,(double)n.r.r}; int dup=0; for(auto&s:seen) dup+= s==key; if(dup>=1) continue; seen.push_back(key); kp.push_back(std::move(n)); if((int)kp.size()>=BEAM)break;} beam=std::move(kp); }
  if(done.empty()){printf("het gio, runs %lld\n",RUNS); done=beam; if(done.empty())return 1;}
  auto rec=[&](const N&n){return n.r.cost;}; std::sort(done.begin(),done.end(),[&](const N&a,const N&b){return rec(a)<rec(b);}); N& B=done[0]; {std::string fo=arg(c,v,"--force",""); if(!fo.empty()){B.ch.clear(); size_t i=0; while(i<fo.size()){B.ch.push_back(atoi(fo.c_str()+i)); i=fo.find(',',i); if(i==std::string::npos)break; ++i;}}}
  const char* dp=arg(c,v,"--dump",""); if(*dp) dump=fopen(dp,"w"); const char* out=arg(c,v,"--log",""); static DatasetLogger lg(rt->GetStorageForRender(),const_cast<IntentStorage*>(&rt->GetIntentStorage())); if(*out){lg.BeginMatch(out,F.header.matchId);lg.SetOpponentHumanControlled(false);logger=&lg;}
  if(int cut=atoi(arg(c,v,"--cut","0"))) LAST=cut-1; printf("ch=");for(int x:B.ch)printf("%d,",x);printf("\n");
  Res z=Run(B.ch,0); if(logger)lg.EndMatch(); if(dump)fclose(dump);
  printf("ket_qua: ti_so %d-%d diem %zu bad %d/%lld act %d actbad %d cost %.1f runs %lld giay %.1f f1 %lld chon",z.l,z.r,z.pts.size(),z.bad,LAST+1,z.acts,z.actBad,z.cost,RUNS,now()-T0,z.f1); for(int x:B.ch) if(x<100)printf(" %d",x);else printf(" %c",(x-100)%2?'V':'g'); printf("\n");
}
