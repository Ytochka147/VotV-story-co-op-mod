using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace StoryCoop {
    internal sealed partial class Launcher {
        void SetBusy(bool value) {
            busy=value;
            foreach(var b in tabs)b.Enabled=!value;
            foreach(Control c in new Control[]{go,import,restore,browse,select,network,slot,nick,voice,windowed,joinCode,hostRest,language,capacity})c.Enabled=!value;
            if(!value){copy.Enabled=false;SlotState();Footer();}
            else go.Text=L.T("Подготовка…");
        }
        bool Running(){
            foreach(var p in Process.GetProcessesByName("VotV-Win64-Shipping")){
                using(p)try{
                    if(String.Equals(p.MainModule.FileName,Path.Combine(setup.Game,Setup.Shipping),StringComparison.OrdinalIgnoreCase))return true;
                }catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){}
            }
            return false;
        }
        async void StartGame() {
            if(busy)return;
            try{
                if(Running())throw new IOException(L.T("Эта копия VotV уже запущена."));
                if(!setup.Installed && srcPath.Length==0){ChooseSource();if(srcPath.Length==0)return;}
                session=new Session{Root=setup.Root,Seats=tab==0?HostSeats:2,HostRest=hostRest.Checked,Nick=nick.Text.Trim(),Voice=voice.Checked,Windowed=windowed.Checked,
                    Mode=tab==0?(select.SelectedIndex==0?Route.New:Route.Continue):tab==1?Route.Join:Route.Menu};
                if(session.Mode==Route.New && !CreateThroughGame()){session=null;return;}
                if(session.IsHost) {
                    if(!Invitation.ValidAddress(network.Text.Trim()))throw new Exception(L.T("Выбери IPv4 своего компьютера в общей сети."));
                    session.Slot=select.SelectedIndex==0?slot.Text.Trim():(string)select.SelectedItem;
                }
                if(tab==1)session.Invite=Invitation.Decode(joinCode.Text);
                var start=session.Prepare();reportHint="";
                SetBusy(true);
                Notify(L.T("Подготовка игры"),L.T("Первое копирование может занять несколько минут."),false);
                var progress=new Progress<string>(text=>{if(busy && game==null)state.Text=text;});
                string[] prefs={session.Nick,network.Text.Trim(),session.Voice?"on":"off",srcPath,session.Windowed?"windowed":"default",HostSeats.ToString()};
                await Task.Run(delegate{
                    setup.Prepare(srcPath,((IProgress<string>)progress).Report);
                    Catalog.SeedNew(worlds.Saves);
                    if(session.Mode!=Route.Join)worlds.Snapshot();
                    File.WriteAllLines(Preferences,prefs);
                    foreach(var name in new[]{"multivoid.log","UE4SS.log"}) {
                        var f=Path.Combine(session.Bin,name);
                        if(!File.Exists(f))continue;
                        var prev=f+".previous";
                        File.Copy(f,prev,true);
                        using(var clear=new FileStream(f,FileMode.Truncate,FileAccess.Write,FileShare.None)){}
                    }
                });
                await SetupContent(start,progress);
                game=Process.Start(start);
                if(game==null)throw new IOException(L.T("Windows не запустила VotV."));
                launched=DateTime.UtcNow;
                saveHandled=savePending=retries=0;
                copied=DateTime.MinValue;lastSave=null;saveWarning=null;pendingFix=null;
                if(tab==1)joinCode.Clear();
                Footer();go.Text=L.T("Игра запущена");
                Notify(L.T("Запуск VotV…"),L.T("Окно игры откроется отдельно. Эту панель можно свернуть."),false);
                timer.Start();
            }catch(OperationCanceledException){
                if(game==null){StopContent();session=null;ClearRide();SetBusy(false);}
                Notify(L.T("Готово к запуску"),MediaText("Проверь папки Assets и код хоста.","Check Assets folders and the host code.","Перевір теки Assets й код хоста."),false);
            }catch(Exception e){
                if(game==null){StopContent();session=null;ClearRide();SetBusy(false);}
                Notify(L.T("Не удалось запустить игру"),e.Message,true);
            }
        }
        void CopyCode(){
            try{
                if(session==null || !session.IsHost || !session.Ready || !session.Listening || game==null || game.HasExited)
                    throw new Exception(L.T("Дождись загрузки мира."));
                if(!CanCopyAtv())return;
                var code=new Invitation{HostRest=session.HostRest,Content=session.Share!=null,Address=session.Share==null?network.Text.Trim():session.Share.BoundAddress,HostKey=session.HostKey,Secret=session.Secret}.Encode();
                Clipboard.SetText(code);
                Notify(L.T("Код скопирован"),L.T("Отправь этот код каждому гостю лично. В нём есть адрес и пароль партии."),false);
                copied=DateTime.UtcNow;
            }catch(Exception e){Notify(L.T("Не удалось скопировать код"),e.Message,true);}
        }
        DateTime copied=DateTime.MinValue;
        int saveHandled,savePending,retries;
        DateTime saveDue;
        string lastSave,saveWarning;
        GuestFix pendingFix;
        async Task RecordDay(bool finishing){
            if(!session.IsHost || session.SaveCount==saveHandled)return;
            if(savePending!=session.SaveCount){
                savePending=session.SaveCount;retries=0;pendingFix=null;saveDue=DateTime.UtcNow.AddSeconds(2);
            }
            if(!finishing && DateTime.UtcNow<saveDue)return;
            try{
                string slotName=session.Slot;
                var day=await Task.Run(()=>{
                    pendingFix=!session.CanAdjustDuoPose || session.Ride.SeatedAtSave ? null : GuestFix.Prepare(worlds,slotName,session.Positions);
                    return worlds.Checkpoint(slotName,pendingFix);
                });
                saveHandled=savePending;lastSave=day.TimeLabel;saveWarning=null;
                slot.Visible=false;savedAt.Visible=true;
                slotTitle.Text=L.T("Последнее сохранение");savedAt.Text=day.TimeLabel;
            }catch(Exception e){
                if(++retries>=3 || finishing){
                    saveHandled=savePending;
                    saveWarning=L.T("Не удалось сделать копию за день. ")+e.Message;
                }else saveDue=DateTime.UtcNow.AddSeconds(3);
            }
        }
        async void Poll(){
            if(game==null)return;
            timer.Stop();
            try {await UpdateStatus();}
            catch(Exception e){Notify(L.T("Не удалось обновить состояние"),e.Message,true);}
            finally{if(game!=null)timer.Start();}
        }
        async Task UpdateStatus(){
            if(game.HasExited){
                int exit=game.ExitCode;
                string slotToSelect=session.Slot;
                StopContent();game.Dispose();game=null;
                copy.Enabled=false;
                Notify(L.T("Игра закрыта"),L.T("Проверяю сохранения…"),false);
                try {
                    string backup=null;
                    try{session.ReadLog();session.ReadIcons();}catch(IOException){}catch(UnauthorizedAccessException){}
                    await RecordDay(true);
                    if(session.CanAdjustDuoPose && pendingFix!=null){
                        try{await Task.Run(()=>pendingFix.Apply(worlds.Saves,worlds.Players,worlds.Backups));}
                        catch(Exception e){saveWarning=L.T("Проверь позицию гостя. ")+e.Message;}
                    }
                    if(session.Mode!=Route.Join)backup=await Task.Run(()=>worlds.Snapshot());
                    LoadWorlds(slotToSelect);
                    Notify(exit==0?L.T("Партия завершена"):L.T("VotV завершилась с кодом ")+exit,
                        exit!=0?L.T(@"Проверь Game\VotV\Binaries\Win64\multivoid.log и UE4SS.log."):backup==null?L.T("Можно начать следующую партию."):L.T("Резервная копия в Backups  /  ")+Path.GetFileName(backup),exit!=0);
                    if(saveWarning!=null)Notify(L.T("Проверь копии сохранений"),saveWarning,true);
                }catch(Exception e){Notify(L.T("Проверь резервную копию"),e.Message,true);}
                try{
                    if(session.Mode!=Route.Menu)reportHint=await Task.Run(()=>CheckItems.Summary(setup.Root,session.Log,session.IsHost?"host":"guest"));
                }catch(Exception){reportHint=L.T("Не удалось записать сводку. Проверь журнал через CheckItems.exe.");}
                session=null;ClearRide();SetBusy(false);
                return;
            }
            try {
                session.ReadLog();session.ReadIcons();
                if(session.Disconnected||session.Ride.Expired)StopContent();
                else ShowContent();
                await RecordDay(false);
                UpdateAtvPanel();
                copy.Enabled=session.IsHost && session.Listening && session.Ready && session.HostKey!=null && !session.Ride.Expired && !session.Failed;
                if((DateTime.UtcNow-copied).TotalSeconds<5 && copy.Enabled)return;
                if(session.IsHost && session.Ride.Expired){Notify(L.T("Приглашение закрыто"),L.T("Для нового подключения закрой VotV и снова запусти мир через StoryCoop ATV."),true);return;}
                if(session.Failed){Notify(L.T("Ошибка соединения"),session.LastError,true);return;}
                if(session.Disconnected){Notify(L.T("Соединение закрыто"),L.T("Закрой игру для нового подключения через лаунчер."),true);return;}
                string wait=L.T("Игра создаёт значки. Открытый инвентарь обновится автоматически.");
                if(session.Mode==Route.Menu){
                    if(creatingStory)Notify(L.T("Новый сюжетный мир"),L.T("После сохранения закрой игру. Затем выбери свой мир и нажми «Продолжить сюжет»."),false);
                    else Notify(L.T("Запуск через меню игры"),session.CatalogLoading?wait:L.T("Для настройки сетевой партии открой Multiplayer."),false);
                }else if(session.Ready) {
                    string status=session.IsHost?String.Format(L.T("В мире  {0} / {1}"),session.Peers+1,session.EffectiveSeats):L.T("Подключено к хосту");
                    string help=session.IsHost?(session.Peers+1>=session.EffectiveSeats?
                        L.T("Все места заняты. Перед выходом сохрани мир по F5."):
                        L.T("Код один для всех гостей. Передай его лично каждому. F5 сохраняет мир и профили игроков.")):
                        session.Parked?L.T("Предметы по хосту включены. Хост сохраняет мир и твой инвентарь."):L.T("Обычная физика bg447. Хост сохраняет мир и твой инвентарь.");
                    if(session.IsHost && network.Text.Trim()=="127.0.0.1")
                        help="Porthole   /   UDP 47621"+(session.Share==null?"":"   +   TCP 47622   /   StoryCoop.exe");
                    else if(session.IsHost && network.Text.Trim().StartsWith("127."))help=L.T("Адрес 127.x работает только на этом ПК. Для других игроков выбери свой IPv4 в LAN или VPN.");
                    if(lastSave!=null && session.Connected)help=pendingFix==null?
                        L.T("Мир сохранён. Первая копия за игровой день доступна через «Из копии»."):
                        L.T("Мир сохранён. Уточнённая позиция гостя применится после выхода хоста.");
                    if(session.CatalogReady)status+=L.T("   ·   Значки готовы");
                    bool changed=session.IsHost&&session.EffectiveSeats!=session.Seats;
                    if(changed)help=L.T("Лимит мест в игре изменился. Проверь настройки хоста в Multivoid.");
                    Notify(status,saveWarning??(session.CatalogLoading?wait:help),saveWarning!=null||changed);
                }else if((DateTime.UtcNow-launched).TotalMinutes>2.5) {
                    Notify(L.T("Ожидание затянулось"),L.T("Проверь окно игры, версию 0.9.0n, адрес сети и доступность порта 47621 UDP."),true);
                }else Notify(session.IsHost?L.T("Загрузка сюжетного мира…"):session.Ride.Admitted?L.T("Получение мира хоста…"):L.T("Подключение к хосту…"),
                    session.IsHost?L.T("После загрузки станет доступна кнопка «Скопировать код»."):L.T("Дождись появления персонажа. Для входа нужен актуальный код."),false);
            }catch(IOException){}catch(UnauthorizedAccessException e){Notify(L.T("Нет доступа к журналу игры"),e.Message,true);}
        }
    }

    static class Program {
        [STAThread] static void Main(){
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            string root=AppDomain.CurrentDomain.BaseDirectory;
            try{
                using(var guard=new FileStream(Path.Combine(root,"launcher.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None))
                {
                    if(!File.Exists(Path.Combine(root,"language.txt"))&&!L.Choose())return;
                    L.Read(root);
                    Action<Launcher> restore=null;
                    do{
                        using(var form=new Launcher(root)){
                            if(restore!=null)restore(form);
                            Application.Run(form);restore=form.RestoreInputs;
                        }
                    }while(restore!=null);
                }
            }catch(IOException e){MessageBox.Show(L.T("Проверь, что папка доступна для записи и лаунчер уже не открыт.\n")+e.Message,"StoryCoop");}
            catch(Exception e){MessageBox.Show(e.Message,"StoryCoop");}
        }
    }
}
