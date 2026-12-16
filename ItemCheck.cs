// StoryCoop item/seat log reader for Multivoid. No networking and no game writes.
using System;
using System.IO;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using System.Linq;
using System.Collections.Generic;

internal static class CheckItems {
    // Code, severity, short description, exact start of payload, required fragments.
    static readonly string[][] rules=new string[][]{
        new[]{"POSTER_PUT","·","Гость просит повесить плакат","building_ask: CLIENT asked the host:","a poster put up"},
        new[]{"POSTER_TAKE","·","Гость просит снять плакат","building_ask: CLIENT asked the host:","a poster taken down"},
        new[]{"POSTER_UP","+","Хост повесил плакат по запросу","building_ask: HOST did slot","ask (op 2)"},
        new[]{"POSTER_DOWN","+","Хост снял плакат по запросу","building_ask: HOST did slot","ask (op 3)"},
        new[]{"POSTER_REJECT","?","Хост отклонил размещение плаката","building_ask: HOST slot","ask (op 2,"},
        new[]{"POSTER_KEEP","?","Хост отклонил снятие плаката","building_ask: HOST slot","ask (op 3,"},
        new[]{"CHAIR_HOST","·","Хост закрепил за гостем место","chair_seat: HOST slot","sits on chair eid="},
        new[]{"CHAIR_ATTACH","+","Модель игрока привязана к мебели","puppet_seat: slot","seated on chair:","(attached)"},
        new[]{"CHAIR_STAND","·","Хост подтвердил, что гость встал","chair_seat: HOST slot","got up from chair eid="},
        new[]{"CHAIR_MISSING","!","Место на мебели не найдено","chair_seat:","resolves to no seat"},
        new[]{"SEAT_POSE","!","Анимация посадки не включилась","puppet_seat:","the AnimBP took no seat pose"},
        new[]{"MISS","!","Нет модели для потока координат","remote_prop:","SUSTAINED unresolved pose stream"},
        new[]{"FOUND","+","Предмет снова сопоставлен","unresolved_pose_ledger:","RESOLVED after"},
        new[]{"REST","+","Координаты исправлены по хосту","prop_rest_sync:","put at the host's rest"},
        new[]{"DRIFT","!","Исчерпаны поправки, смещение осталось","prop_rest_sync:","still off by","left alone"},
        new[]{"REST_ASK","·","Запрос координат после сдвига","prop_rest_sync:","host's rest is asked"},
        new[]{"BUSY","·","Отказ при занятом или прибитом предмете","prop_hold_claim:","refused"},
        new[]{"CONFLICT","!","Отказ относится к другому предмету","prop_hold_claim:","names another prop than"},
        new[]{"NO_ENTRY","?","Подтверждён захват без локальной записи","[PROP-SYNC] CLIENT granted without an entry","eid="},
        new[]{"DROP_CAP","!","Очередь появления предметов переполнена","[PROP-DROP] client pending-place cap",""},
        new[]{"THROW","·","Хост ограничил скорость броска","prop_throw: HOST clamped",""},
        new[]{"GHOST","!","Старая запись осталась после входа","join_membership_sweep:","SURVIVED"},
        new[]{"BIRTH","!","Пропущено наблюдение за созданием","grab_hook:","Init watch is DEAD"},
        new[]{"DESTROY","!","Отключена передача удаления","grab_hook:","destroy broadcast disabled"},
        new[]{"LOST","!","Контейнер сообщил о потере предмета","container_act:","item is lost"},
        new[]{"OWED","!","Не удалось вернуть предмет","container_act:","and lost"},
        new[]{"COUNT","!","Убрано больше одной записи контейнера","container_act:","by more than the one record"},
        new[]{"BLOCK","!","Запись контейнера не отправляется","container_act:","not sendable"},
        new[]{"LATE","?","Подтверждение контейнера просрочено","container_act:","older than the host's hold"},
        new[]{"UNREAD","?","Итог изъятия не прочитан","container_act: take","done UNREAD"},
        new[]{"CAP","!","Содержимое контейнера превышает лимит","container_contents:","not sent"},
        new[]{"UNRESOLVED","!","Контейнер не удалось прочитать","container_contents:","never became readable"},
        new[]{"NO_INV","!","Инвентарь контейнера не найден","container_contents:","never resolved"},
        new[]{"SAVE","!","Ошибка восстановления профиля","player_inventory[client]:","ApplyToSaveObject FAILED"},
        new[]{"PROFILE","!","Данные профиля не разобраны","player_inventory[client]:","failed to deserialize"},
        new[]{"PROFILE_CAP","!","Профиль превышает лимит","player_inventory[client]:","past the"},
        new[]{"NO_PROFILE","?","При загрузке отсутствовал профиль хоста","player_inventory[client]:","SaveObjectReady with no profile"},
        new[]{"ASK","·","Запрос на размещение или снятие","building_laid_ask: CLIENT","asked of the host"},
        new[]{"GRANT","·","Хост разрешил действие","building_laid_ask: HOST",") granted"},
        new[]{"CLIENT_DONE","·","Гость выполнил действие","building_laid_ask: CLIENT","done sent","ok=1"},
        new[]{"CLIENT_FAIL","!","Гость не отправил подтверждение","building_laid_ask: CLIENT","done sent","ok=0"},
        new[]{"LAID","+","Хост воссоздал разложенный предмет","building_laid_ask: HOST","laid here from its record"},
        new[]{"REMOVED","+","Хост снял предмет","building_laid_ask: HOST","took up the piece"},
        new[]{"LIGHTS","+","Хост принял гирлянду","building_laid_ask: HOST","string of lights finished"},
        new[]{"DENY","?","Отказ при размещении или снятии","building_laid_ask:","refused"},
        new[]{"DROP","!","Отброшено сообщение размещения","building_laid_ask: HOST","message dropped"},
        new[]{"BAG","!","Смена состояния спальника не передана","sleepingbag_sync:","not sent"},
        new[]{"BAG_NO","?","Хост отклонил действие со спальником","sleepingbag_sync:","DENY slot="},
        new[]{"BAG_OK","+","Хост обработал спальник","sleepingbag_sync:","HOST ran"},
        new[]{"CRAFT_LOST","!","Запрос крафта не отправлен","craft_sync:","craft is lost"},
        new[]{"SNAPSHOT","!","Предмет пропущен при отправке мира","snapshot: row for eid=","left out"},
        new[]{"REKEY","!","После появления не привязан ключ движения","remote_prop::OnSpawn:","prop unreachable via host PropPose"},
        new[]{"RECORD_CAP","!","Запись предмета превышает лимит","prop_save_data:","not sent"},
        new[]{"BUILD_LOAD","!","Не применились свойства размещённого предмета","building_apply:","loadData did not run"},
        new[]{"BUILD_KEY","!","Копия размещённого предмета не совпала","building_apply: eid=","not applied"},
        new[]{"STICK","!","Переполнена очередь креплений","prop_stick_sync:","pending full"},
        new[]{"WIRE","!","Провод остался только у хоста","wire_sync: HOST","no key"},
        new[]{"CIRCUIT","!","Отслеживание проводов не работает","wire_sync:","wire watch is not live"},
        new[]{"FOOD","!","Действие с едой осталось локальным","prop_food_sync:","bite stays on its copy"},
        new[]{"FOOD_DROP","!","Пропущено обновление еды","prop_food_sync:","dropped the oldest"},
        new[]{"ACTION","?","Подтверждение действия не передано","prop_act: the grant","was not sent"},
        new[]{"FLAGS","?","Флаги предмета не отправлены","prop_tool_flags: the flags","were not sent"},
        new[]{"BUCKET","?","Не отправлено состояние ведра","bucket_sync:","refused by the transport"},
        new[]{"TRASH","!","Не удалось создать копию мусора","trash_collect:","cannot mirror"},
        new[]{"DRIVE","!","Вместо диска найден другой предмет","drive_sync:","is not a prop_drive_C"},
        new[]{"DATA","!","Данные диска не отправлены","drive_payload_sync: CLIENT","row was not sent"},
        new[]{"DATA_DENY","?","Хост отклонил данные диска","drive_payload_sync: HOST","refused slot"},
        new[]{"RACK_RACE","?","Конфликт операций со стойкой","drive_rack: rack eid=","RACED"},
        new[]{"RACK_DENY","?","Хост отклонил действие со стойкой","drive_rack: rack op=","DENIED by host"},
        new[]{"SIGNAL","!","Данные сигнала при записи различаются","signal_sync: the game stored row","first difference"},
        new[]{"SIGNAL_QUEUE","?","Очередь сигналов перегружена","signal_sync:","BACKPRESSURE ON"},
        new[]{"SIGNAL_OK","+","Очередь сигналов обработана","signal_sync:","apply park drained"},
        new[]{"ORDER_BIG","!","Превышен размер заказа","order_sync:","NOT forwarding"},
        new[]{"ORDER_VIEW","!","Не прочитан список покупок","order_queue:","order of no items"},
        new[]{"PHOTO","!","Изображение не записано у гостя","photo_sync: CLIENT","was not written here"},
        new[]{"PRINT","!","Снимок не попал в сохранение хоста","photo_sync: HOST","was not filed in the save"},
        new[]{"SEAT","+","Пассажир сел","atv_passenger:","seated as the passenger on ATV"},
        new[]{"EXIT","+","Пассажир вышел","atv_passenger:","off ATV "},
        new[]{"ATV_DENY","?","Отказ в посадке","atv_passenger:","refused"},
        new[]{"ATV_LOST","!","Нет ответа на посадку","atv_passenger:","no answer"},
        new[]{"ATV_FAIL","!","Посадка не состоялась","atv_passenger:","did not take"},
        new[]{"PEER","·","Соединение с игроком","net: peer slot "," CONNECTED ("},
        new[]{"END","·","Сетевой сеанс остановлен","net: session stopped",""},
        new[]{"GRAB_BIG","!","При захвате копия переместилась больше чем на метр","[PROP-CORRECT] eid=","path=hold-first-pose moved="},
        new[]{"GRAB_SHIFT","·","Поправка при захвате до метра","[PROP-CORRECT] eid=","path=hold-first-pose moved="},
        new[]{"RELEASE_SHIFT","·","Поправка при отпускании","[PROP-CORRECT] eid=","path=release-pose moved="},
        new[]{"END_SHIFT","·","Поправка в конце движения","[PROP-CORRECT] eid=","path=drive-end moved="},
        new[]{"COAST_CAP","?","Достигнут лимит передачи движения","prop_drive_host: coast refused past kMaxCoasting (","this session"},
        new[]{"REST_CAP","+","Отправлена позиция после ограничения","prop_rest_sync:","refused a row by the coast cap","its pose sent"},
        new[]{"REST_TOTAL","·","Итог наблюдения после превышения лимита","prop_rest_sync: session end --","coast cap refused were watched"},
        new[]{"SPAWN_QUEUE","?","Переполнена очередь новых предметов","host_spawn_watcher: pending-finished cap","hit"},
        new[]{"HAND_BIG","!","Состояние предмета в руке не передано из-за размера","hand_record: the hand's","over the lane's ceiling -- not sent"},
        new[]{"HAND_BAD","!","Не прочитано состояние предмета в руке","hand_record: the hand's","record could not be read"},
        new[]{"NO_CLASS","!","Запись сделана без класса предмета","save_record:","written WITHOUT their class"},
        new[]{"NO_DRIVE_ID","?","На хосте нет номера для движения предмета","[PROP-DRIVE] HOST refused: actor","has no host element id"},
        new[]{"WOKE","?","Копия сама возвращается к симуляции","[PROP-DRIVE] CLIENT eid=","re-latched"},
        new[]{"TAKE_OK","+","Контейнер подтвердил изъятие","container_act: slot=","take final,"},
        new[]{"PUT_OK","+","Контейнер подтвердил вложение","container_act: slot=","put committed, inserted"},
        new[]{"CMT","·","Хост принял результат операции с контейнером","container_act: slot=","commit -> done"},
        new[]{"TAKE_REQ","·","Контейнер разрешил изъятие","container_act: slot=","take -> grant"},
        new[]{"PUT_REQ","·","Контейнер разрешил вложение","container_act: slot=","put-record -> grant"},
        new[]{"BIND_START","·","Сверка предметов после входа началась","join_membership_sweep: claim tracking ARMED",""},
        new[]{"BIND_DONE","+","Сверка объектов с хостом завершена","join_membership_sweep: claim sweep --","unclaimed locals destroyed"},
        new[]{"BIND_ABORT","!","Сверка объектов прервана, возможны лишние копии","join_membership_sweep: claim sweep ABORTED",""},
        new[]{"BIND_GAP","!","Снимок мира не пришёл, сверка пропущена","join_membership_sweep: no snapshot bracket",""},
        new[]{"BIND_KEEP","?","Остались неподтверждённые объекты","join_membership_sweep: completeness floor KEPT",""},
        new[]{"BIND_MISS","?","Для записей хоста нет местной копии","join_membership_sweep:","keyless host row(s) hold no live actor"},
        new[]{"PILE_AMBIG","?","Для кучи мусора есть несколько подходящих копий","[PILE] BIND SKIP eid=","native twins"},
        new[]{"PILE_HOLD","?","Ком мусора пропущен при загрузке","trash_native_hold:","the load catch missed them"},
        new[]{"PILE_ABSENT","!","Хост не находит выбранную кучу мусора","[GRAB-INTENT] DENIED eid=","eid unresolvable on the host"},
        new[]{"PILE_LOCK","·","Мусор уже держит другой игрок","[GRAB-INTENT] DENIED eid=","already HELD"},
        new[]{"PILE_ASK","·","Гость просит поднять мусор","[GRAB-INTENT] CLIENT SENT eid=","pending grab"},
        new[]{"PILE_NO","?","Хост не подтвердил подбор мусора","[GRAB-INTENT] CLIENT grab REFUSED eid=",""},
        new[]{"PILE_OK","+","Подбор мусора подтверждён","[GRAB-INTENT] CLIENT carry CONFIRMED eid=",""},
        new[]{"HIT_LOST","!","Удар гостя потерян до привязки предмета","hit_target_prop: a swing at a prop not yet bound","is lost"},
        new[]{"HIT_SEND","·","Гость отправил удар по предмету","hit_target_prop: sent eid=","seq="},
        new[]{"HIT_GRANT","+","Хост передал гостю расчёт результата удара","hit_target_prop: elected slot ","for eid="},
        new[]{"HIT_WAIT","·","Разрушение ожидает решения хоста","prop_damage_gate: a lethal ","awaiting its grant is held"},
        new[]{"HIT_REPLAY","+","Урон применён после подтверждения","prop_damage_gate: the held impactDamage replays",""},
        new[]{"BREAK_OK","+","Хост разбил контейнер и высыпал содержимое","container_break: slot ","broke '","host's copy breaks and spills"},
        new[]{"BREAK_LOST","!","Запрос на разрушение не попал в очередь","container_break: this client's","is dropped"},
        new[]{"PARK_WAKE","·","Предмет снова двигался, хост восстановил положение","prop_rest_park: a parked ","was simulating again"},
        new[]{"MEDIA_OFF","?","Multivoid скрывает этот тип контента","content_policy: ","show=no"},
        new[]{"MEDIA_ROW","!","Не удалось прочитать список ТВ или радио","media_device: the struct_tv layout did not resolve",""},
        new[]{"BREAK_NO","?","Отказ при разрушении контейнера","container_break: slot","is refused"},
        new[]{"RULE","·","Действие не подходит для состояния предмета","prop_act: slot ","-> wrong-family"},
        new[]{"NO_MONEY","·","Отказ заказа из-за недостатка средств","order_sync: REFUSING order","balance is short"},
        new[]{"ORDER_NO","?","Хост отклонил заказ","order_sync: REFUSING order",""},
        new[]{"LOCAL_ONLY","·","Индивидуальный предмет исключён из общего мира","[PROP-DROP] HOST refusing spawn","is per-player"},
        new[]{"NO_BIRTH","!","Хост отклонил появление предмета","[PROP-DROP] HOST refusing spawn",""},
        new[]{"CRAFT","?","Хост отказал в создании предмета","craft_sync: HOST slot ","refused ("},
        new[]{"CRAFT_NO","?","Гость не может отправить действие крафта","craft_sync: CLIENT a craft","refused"},
        new[]{"NO_SEAT","·","Квадроцикл занят","atv_authority: refused","seated"},
        new[]{"ATV_COPY","?","Отклонение копии квадроцикла","atv: a parked mirror would not stay",""},
        new[]{"RUG_ITEM","·","Создан свёрнутый ковёр","grab_hook[Aprop.Init POST]: HOST broadcasting SPAWN","cls='prop_rug_C'"},
        new[]{"SYNC_READY","+","Гость загрузил мир хоста","rig: READY peer-world-ready slot=",""},
        new[]{"GUEST_READY","+","Мир получен гостем","rig: READY joined",""},
        new[]{"SAVED","+","Сохранение хоста","player_inventory: the host's world was saved to ",""},
    };
    static readonly Regex lineFormat=new Regex(@"^\[(\d\d:\d\d:\d\d)\] \[(?:INFO |WARN |ERROR|DEBUG|TRACE|INFO|WARN|ERR  )\] (.+)$",RegexOptions.CultureInvariant);
    static readonly Regex entity=new Regex(@"\beid[= ](\d{1,10})\b");
    static readonly Regex sequence=new Regex(@"\bseq[ =](\d{1,10})\b");
    static readonly Regex deviation=new Regex(@"(?:still off by |put at the host's rest, )(\d{1,8}(?:\.\d{1,3})?) cm");
    static readonly Regex delta=new Regex(@"\bpath=(?:hold-first-pose|release-pose|drive-end) moved=(\d{1,9}(?:\.\d{1,3})?) cm\b");
    static readonly Regex cap=new Regex(@"; refused (\d{1,12}) this session");
    static readonly Regex rest=new Regex(@"-- (\d{1,12}) props the coast cap refused were watched, (\d{1,12}) sent at their rest");
    static readonly Regex transfer=new Regex(@"^container_act: slot=(\d{1,3}) id=(\d{1,10}) eid=(\d{1,10}) ");
    static readonly Regex size=new Regex(@"record is (\d{1,10}) B,");
    internal static bool GrabShift(string payload,out double cm) {
        cm=0;
        if(!payload.StartsWith("[PROP-CORRECT] eid=",StringComparison.Ordinal) ||
            payload.IndexOf("path=hold-first-pose moved=",StringComparison.Ordinal)<0)return false;
        var m=delta.Match(payload);
        return m.Success && double.TryParse(m.Groups[1].Value,NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out cm);
    }
    static int Match(string payload){
        for(int i=0;i<rules.Length;i++){
            string[] row=rules[i];
            if(!payload.StartsWith(row[3],StringComparison.Ordinal))continue;
            int k=4;
            while(k<row.Length && payload.IndexOf(row[k],StringComparison.Ordinal)>=0)k++;
            if(k!=row.Length)continue;
            if(row[0]=="GRAB_BIG" || row[0]=="GRAB_SHIFT"){
                double cm;
                if(!GrabShift(payload,out cm) || (row[0]=="GRAB_BIG")!=(cm>100))continue;
            }
            return i;
        }
        return -1;
    }
    static string Tag(Regex re,string data,string label){
        var m=re.Match(data);
        return m.Success ? "  "+label+m.Groups[1].Value : "";
    }
    sealed class State {
        public int[] counts=new int[rules.Length];
        public int lines, recognized, events, section=1, warnings;
        public Queue<string> tail=new Queue<string>();
        public Dictionary<string,int> misses=new Dictionary<string,int>();
        public int previousMisses, grabCount,large,huge,confirmed,openAtEnd;
        public double max;
        long capObserved,capSum,watchSum,sentSum;
        public readonly Queue<string> shifts=new Queue<string>();
        readonly Dictionary<string,string> grants=new Dictionary<string,string>();
        readonly HashSet<string> committed=new HashSet<string>();
        public int OpenMisses {get{return previousMisses+misses.Count;}}
        public void Take(string raw){
            lines++;
            if(raw.Length>32768)return;
            var parsed=lineFormat.Match(raw);
            if(!parsed.Success)return;
            recognized++;
            string data=parsed.Groups[2].Value;
            int i=CheckItems.Match(data);
            if(i<0)return;
            var row=rules[i];
            counts[i]++;events++;
            if(row[1]=="!")warnings++;
            string eid=Tag(entity,data,"eid="),seq=Tag(sequence,data,"seq=");
            if(eid.Length>0){
                if(row[0]=="MISS")misses[eid]=lines;
                if(row[0]=="FOUND")misses.Remove(eid);
            }
            string pos=row[0]=="DRIFT"||row[0]=="REST"?Tag(deviation,data,L.T("см=")):"";
            if(row[0]=="GRAB_BIG"||row[0]=="GRAB_SHIFT"||row[0]=="RELEASE_SHIFT"||row[0]=="END_SHIFT")
                pos=Tag(delta,data,L.T("см="));
            if(row[0]=="HAND_BIG")pos=Tag(size,data,L.T("байт="));
            if(row[0]=="COAST_CAP"){
                var limit=cap.Match(data);
                if(limit.Success){long v=long.Parse(limit.Groups[1].Value,CultureInfo.InvariantCulture);capObserved=Math.Max(capObserved,v);pos=L.T("  отказов ≥ ")+v;}
            }
            if(row[0]=="REST_TOTAL"){
                var pair=rest.Match(data);
                if(pair.Success){watchSum+=long.Parse(pair.Groups[1].Value,CultureInfo.InvariantCulture);sentSum+=long.Parse(pair.Groups[2].Value,CultureInfo.InvariantCulture);}
            }
            if(data.StartsWith("container_act: slot=",StringComparison.Ordinal)){
                var op=transfer.Match(data);
                if(op.Success){
                    string k=op.Value;string expected;
                    seq=L.T("  операция=")+op.Groups[2].Value;
                    if(row[0]=="TAKE_REQ"||row[0]=="PUT_REQ"){
                        grants[k]=row[0]=="TAKE_REQ"?"TAKE_OK":"PUT_OK";committed.Remove(k);
                    }else if(row[0]=="CMT" && grants.ContainsKey(k))committed.Add(k);
                    else if(grants.TryGetValue(k,out expected) && expected==row[0] && committed.Remove(k)){
                        grants.Remove(k);confirmed++;
                    }
                }
            }
            string text=String.Format("{0,3}  {1}  {2,7}  {3} {4,-13}{5}{6}{7}",section,parsed.Groups[1].Value,lines,row[1],row[0],eid,seq,pos);
            double moved;
            if(GrabShift(data,out moved)){
                grabCount++;max=Math.Max(max,moved);
                if(moved>100){
                    large++;if(moved>1000)huge++;
                    if(shifts.Count==100)shifts.Dequeue();shifts.Enqueue(text);
                }
            }
            if(tail.Count>=500)tail.Dequeue();
            tail.Enqueue(text);
            if(row[0]=="END"){previousMisses+=misses.Count;misses.Clear();capSum+=capObserved;capObserved=0;openAtEnd+=grants.Count;grants.Clear();committed.Clear();section++;}
        }
        public string Report(int number){
            var s=new StringBuilder();
            s.AppendLine(L.T("Журнал ")+number+L.T("  |  Строк ")+lines+L.T("  |  В формате Multivoid ")+recognized+L.T("  |  Событий ")+events);
            if(recognized==0)s.AppendLine(L.T("Формат не опознан. Выбери multivoid.log после загрузки мира."));
            else if(events==0)s.AppendLine(L.T("Знакомых событий нет. Проверь версию сборки, время и файл журнала."));
            if(grabCount>0){
                s.AppendLine(String.Format(L.T("При захвате записано поправок {0}, больше 1 м — {1}, больше 10 м — {2}. Максимум {3:0.00} м."),grabCount,large,huge,max/100));
                s.AppendLine(L.T("Это сдвиг копии предмета. Записи меньше 3 см пропускаются. Пик не означает дальность взаимодействия."));
            }
            if(confirmed+openAtEnd+grants.Count>0)s.AppendLine(L.T("Контейнеры. Полных цепочек разрешение → подтверждение → итог  ")+confirmed+L.T(". Без полного итога  ")+(openAtEnd+grants.Count)+L.T(". Повтор, отмена или незаконченная запись возможны."));
            if(capObserved+capSum>0)s.AppendLine(L.T("Счётчик отказов в передаче движения достиг как минимум ")+(capObserved+capSum)+L.T(". Одна вещь может попасть в счётчик много раз."));
            if(watchSum>0)s.AppendLine(L.T("Наблюдений после перегрузки  ")+watchSum+L.T(". В очередь отправки после остановки поставлено  ")+sentSum+".");
            if(shifts.Count>0){
                s.AppendLine(L.T("Крупные сдвиги при захвате, последние ")+shifts.Count+L.T(". Сеанс, время, строка, код, номер, сантиметры."));
                foreach(var shift in shifts)s.AppendLine(shift);
            }
            if(warnings>0)s.AppendLine(L.T("Предупреждений с пометкой !  ")+warnings+L.T(". Найди их в хронологии ниже."));
            if(OpenMisses>0)s.AppendLine(L.T("Для ")+OpenMisses+L.T(" сочетаний сеанса и eid после MISS нет записи FOUND. Это может быть обрыв журнала или удаление предмета."));
            for(int i=0;i<rules.Length;i++)if(counts[i]!=0)
                s.AppendLine(String.Format("  {0} {1,-13}  {2,6}  {3}",rules[i][1],rules[i][0],counts[i],L.T(rules[i][2])));
            if(events>0){
                s.AppendLine();
                s.AppendLine(L.T("Последние ")+tail.Count+L.T(" событий. Сеанс, местное время, номер строки, тип, id предмета или номер действия."));
                foreach(var e in tail)s.AppendLine(e);
            }
            return s.ToString();
        }
    }
    static void Check(bool ok,string name){if(!ok)throw new InvalidDataException(L.T("Ошибка проверки ")+name);}
    internal static void SelfTest(){
        Decor.SelfTest();
        for(int n=0;n<rules.Length;n++){
            string input=String.Join(" ",rules[n].Skip(3));
            if(rules[n][0]=="GRAB_BIG")input+="9999.0 cm";
            if(rules[n][0]=="GRAB_SHIFT")input+="100.0 cm";
            Check(Match(input)==n,rules[n][0]);
            Check(Match("chat: "+input)<0,"chat");
        }
        var state=new State();
        state.Take("[10:15:02] [WARN ] remote_prop: slot 0 key 'private' eid=41 -- SUSTAINED unresolved pose stream");
        Check(state.OpenMisses==1,"MISS");
        state.Take("[10:15:03] [INFO ] unresolved_pose_ledger: slot 0 key 'private' eid=41 RESOLVED after 8 unresolved");
        Check(state.OpenMisses==0,"FOUND");
        state.Take("[10:15:04] [INFO ] prop_rest_sync: 'private' eid=41 corrected 3 times in a minute and still off by 31.4 cm -- left alone");
        state.Take("[10:15:05] [INFO ] chat: atv_passenger: off ATV private");
        state.Take("[10:15:06] [INFO ] building_laid_ask: HOST slot 1's rug_C laid here from its record (seq 19)");
        var report=state.Report(1);
        Check(state.events==4 && !report.Contains("private") && report.Contains("31.4") && report.Contains("seq=19"),"summary");
        var trace=new State();
        trace.Take("[10:15:07] [INFO ] hit_target_prop: sent eid=41 seq=23 dmg=10.4");
        trace.Take("[10:15:08] [WARN ] [GRAB-INTENT] DENIED eid=72 slot=1 -- eid unresolvable on the host (private)");
        trace.Take("[10:15:09] [INFO ] chat: [GRAB-INTENT] CLIENT carry CONFIRMED eid=72");
        trace.Take("[10:15:10] [INFO ] join_membership_sweep: claim sweep -- 100 in-universe actors live, 2 unclaimed locals destroyed (client adopts host world)");
        string snapshot=trace.Report(1);
        Check(trace.events==3&&trace.warnings==1&&snapshot.Contains("seq=23")&&snapshot.Contains("PILE_ABSENT")&&snapshot.Contains("BIND_DONE")&&!snapshot.Contains("private"),"binding");
        var sample=new State();
        sample.Take("[12:00:10] [INFO ] [PROP-CORRECT] eid=92 key='hidden' path=hold-first-pose moved=1234.5 cm (dz -1.0) body=awake");
        sample.Take("[12:00:11] [INFO ] [PROP-CORRECT] eid=93 key='hidden' path=hold-first-pose moved=100.0 cm (dz -1.0) body=awake");
        sample.Take("[12:00:12] [INFO ] craft_sync: session end -- asked 0, crafts run for clients 0, refused 0");
        sample.Take("[12:00:13] [INFO ] container_act: slot=1 id=7 eid=54 take -> grant");
        sample.Take("[12:00:13] [INFO ] container_act: slot=1 id=7 eid=54 commit -> done");
        sample.Take("[12:00:13] [INFO ] container_act: slot=1 id=7 eid=54 take final, the container's dingus called");
        Check(sample.events==5 && sample.large==1 && sample.huge==1 && sample.confirmed==1 && !sample.Report(1).Contains("hidden"),"session");
    }
    static string StartFolder(){
        for(var d=new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);d!=null;d=d.Parent){
            foreach(var prefix in new[]{@"StoryCoop-ATV\Game\","Game\\",""}){
                string sub=Path.Combine(d.FullName,prefix+@"VotV\Binaries\Win64");
                if(Directory.Exists(sub))return sub;
            }
        }
        return AppDomain.CurrentDomain.BaseDirectory;
    }
    static State Scan(string path){
        if(!String.Equals(Path.GetFileName(path),"multivoid.log.previous",StringComparison.OrdinalIgnoreCase) &&
           !String.Equals(Path.GetExtension(path),".txt",StringComparison.OrdinalIgnoreCase) &&
           !String.Equals(Path.GetExtension(path),".log",StringComparison.OrdinalIgnoreCase))throw new InvalidDataException(L.T("Выбери текстовый журнал."));
        var state=new State();
        using(var file=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete))
        using(var reader=new StreamReader(file,Encoding.UTF8,true)){
            string line;
            while((line=reader.ReadLine())!=null)state.Take(line);
        }
        return state;
    }
    internal static string Summary(string root,string path,string side){
        if(!File.Exists(path))return L.T("Журнал пока не создан.");
        var state=Scan(path);
        string folder=Path.Combine(root,"Reports");
        Directory.CreateDirectory(folder);
        if((File.GetAttributes(folder)&FileAttributes.ReparsePoint)!=0)throw new IOException(L.T("Проверь папку Reports."));
        var file="ItemSync-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+"-"+side+".txt";
        using(var output=new FileStream(Path.Combine(folder,file),FileMode.CreateNew,FileAccess.Write,FileShare.None))
        using(var w=new StreamWriter(output,new UTF8Encoding(true))){
            w.WriteLine("StoryCoop ATV 1.4.2 /   bg447-dev   /   "+side+"   /   "+DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
            w.WriteLine(L.T("! — сбой или риск, ? — требует сверки, + — результат, · — наблюдение."));
            w.WriteLine(L.T("Отсутствие записей не доказывает синхронизацию. Сравнивай только одну партию."));
            w.WriteLine(L.T("Сдвиг при захвате — GRAB_BIG. Смещение после покоя — DRIFT или REST. Привязка модели — MISS и FOUND."));
            w.WriteLine(L.T("Для размещения гостем сравни ASK, GRANT, CLIENT_DONE и LAID или REMOVED с общим seq."));
            w.WriteLine();
            w.Write(state.Report(1));
        }
        return L.T("Сводка в Reports. Событий ")+state.events+L.T(", пометок !  ")+state.warnings+".";
    }
#if !STORYCOOP
    [STAThread] static int Main(string[] args){
        try{
            Console.OutputEncoding=Encoding.UTF8;
            SelfTest();
            if(args.Length==1 && args[0]=="--selftest"){Console.WriteLine("OK "+rules.Length);return 0;}
            Application.EnableVisualStyles();if(!L.Choose())return 0;
            using(var pick=new OpenFileDialog{InitialDirectory=StartFolder(),Title=L.T("Выбери журнал Multivoid или два снимка Decor одной партии"),Multiselect=true,Filter="Multivoid|*.log;*.txt;*.log.previous",CheckFileExists=true,RestoreDirectory=true}){
                if(pick.ShowDialog()!=DialogResult.OK)return 0;
                if(pick.FileNames.Length>2)throw new InvalidDataException(L.T("Выбери один или два файла."));
                var result=new StringBuilder();
                bool decor=pick.FileNames.Any(Decor.IsSnapshot);
                if(decor)result.Append(Decor.Compare(pick.FileNames));
                else{
                result.AppendLine(L.T("StoryCoop  /  Предметы и квадроцикл  /  ")+DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
                result.AppendLine(L.T("По журналам в порядке выбора Windows. ! — сбой или риск, ? — требует сверки, + — результат, · — наблюдение."));
                result.AppendLine(L.T("Счётчики относятся к строкам. Отсутствие сообщения не доказывает синхронизацию."));
                result.AppendLine(L.T("Сопоставляй eid и seq только в одной партии. Время на разных ПК может отличаться."));
                result.AppendLine(L.T("Для ковра гостя сравни ASK, GRANT, CLIENT_DONE и LAID или REMOVED с общим seq. Для хоста цепочка может быть короче."));
                int index=0;
                foreach(string file in pick.FileNames){
                    var state=Scan(file);
                    index++;
                    Console.WriteLine(L.T("Журнал ")+index+"  "+Path.GetFileName(file));
                    result.AppendLine();result.Append(state.Report(index));
                }
                }
                using(var save=new SaveFileDialog{Title=L.T("Сохранить сводку без исходных строк, адресов и кодов входа"),FileName=(decor?"DecorCheck-":"ItemSync-")+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".txt",DefaultExt="txt",Filter=L.T("Текст|*.txt"),RestoreDirectory=true}){
                    if(save.ShowDialog()!=DialogResult.OK)return 0;
                    using(var output=new FileStream(save.FileName,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                    using(var writer=new StreamWriter(output,new UTF8Encoding(true)))writer.Write(result.ToString());
                    MessageBox.Show(decor?L.T("Сравнение декора сохранено. Строки с ! показывают расхождения."):L.T("Сводка сохранена в файле ")+save.FileName+L.T(".\r\nСверь время сбоя с пометками ! и ? в хронологии."),"StoryCoop");
                }
            }
            return 0;
        }catch(Exception e){if(args.Contains("--selftest")){Console.Error.WriteLine(e);return 1;}MessageBox.Show(e.Message,L.T("Проверка журналов"),MessageBoxButtons.OK,MessageBoxIcon.Warning);return 1;}
    }
#endif
}
