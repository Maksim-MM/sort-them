using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.Localization;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Metadata;
using UnityEngine.Localization.Settings;

namespace SortThem.Editor
{
    public static class LocalizationSetup
    {
        [MenuItem("SortThem/1. Localization Setup")]
        public static void Setup()
        {
            EditorAssets.EnsureFolder(Paths.Localization);

            var settings = LocalizationEditorSettings.ActiveLocalizationSettings;
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<LocalizationSettings>();
                settings.name = "LocalizationSettings";
                AssetDatabase.CreateAsset(settings, Paths.Localization + "/LocalizationSettings.asset");
                LocalizationEditorSettings.ActiveLocalizationSettings = settings;
            }

            EnsureLocale(SystemLanguage.English, "en");
            EnsureLocale(SystemLanguage.Russian, "ru");

            var selectors = settings.GetStartupLocaleSelectors();
            if (selectors.Count == 0)
            {
                selectors.Add(new SystemLocaleSelector());
                selectors.Add(new SpecificLocaleSelector { LocaleId = new LocaleIdentifier("en") });
            }
            if (settings.GetAvailableLocales() == null) settings.SetAvailableLocales(new LocalesProvider());
            if (settings.GetStringDatabase() == null) settings.SetStringDatabase(new LocalizedStringDatabase());
            if (settings.GetAssetDatabase() == null) settings.SetAssetDatabase(new LocalizedAssetDatabase());
            EditorUtility.SetDirty(settings);

            var coll = LocalizationEditorSettings.GetStringTableCollection(LocUtil.TableName);
            if (coll == null)
            {
                EditorAssets.EnsureFolder(Paths.Localization + "/Tables");
                coll = LocalizationEditorSettings.CreateStringTableCollection(LocUtil.TableName, Paths.Localization + "/Tables");
            }
            if (!coll.SharedData.Metadata.HasMetadata<PreloadAssetTableMetadata>())
            {
                coll.SharedData.Metadata.AddMetadata(new PreloadAssetTableMetadata { Behaviour = PreloadAssetTableMetadata.PreloadBehaviour.PreloadAll });
                EditorUtility.SetDirty(coll.SharedData);
            }

            SetUiStrings();

            var aa = AddressableAssetSettingsDefaultObject.Settings;
            if (aa != null)
            {
                aa.BuildAddressablesWithPlayerBuild = AddressableAssetSettings.PlayerBuildOption.BuildWithPlayer;
                EditorUtility.SetDirty(aa);
            }

            AssetDatabase.SaveAssets();
            Debug.Log("SortThem: localization ready");
        }

        static void EnsureLocale(SystemLanguage language, string code)
        {
            if (LocalizationEditorSettings.GetLocale(new LocaleIdentifier(code)) != null) return;
            var locale = Locale.CreateLocale(language);
            AssetDatabase.CreateAsset(locale, Paths.Localization + "/Locale_" + code + ".asset");
            LocalizationEditorSettings.AddLocale(locale);
        }

        static void SetUiStrings()
        {
            LocUtil.Set("ui.cars", "Машинки", "Cars");
            LocUtil.Set("ui.shelves", "Полки", "Shelves");
            LocUtil.Set("ui.collectibles", "Канистры", "Canisters");
            LocUtil.Set("ui.crates", "Ящики запчастей", "Parts crates");
            LocUtil.Set("ui.special_level", "Улучшений: {0}/{1}", "Upgrades: {0}/{1}");
            LocUtil.Set("ui.special_next", "Следующая деталь: {0}", "Next part: {0}");
            LocUtil.Set("ui.special_done", "Все детали установлены", "All parts installed");
            LocUtil.Set("ui.special_hold", "Удерживай, чтобы улучшить", "Hold to upgrade");
            LocUtil.Set("ui.special_max", "Максимум", "Maxed out");
            LocUtil.Set("ui.reset_confirm", "Вы точно хотите сбросить весь прогресс и начать заново?", "Reset all progress and start over?");
            LocUtil.Set("ui.cancel", "Отмена", "Cancel");
            LocUtil.Set("ui.yes", "Да, сбросить", "Yes, reset");
            LocUtil.Set("ui.terminal", "Терминал улучшений", "Upgrade Terminal");
            LocUtil.Set("ui.close", "Закрыть", "Close");
            LocUtil.Set("ui.buy", "Купить", "Buy");
            LocUtil.Set("ui.max", "Макс.", "Max");
            LocUtil.Set("ui.pause", "Пауза", "Pause");
            LocUtil.Set("ui.resume", "Продолжить", "Resume");
            LocUtil.Set("ui.save", "Сохранить", "Save");
            LocUtil.Set("ui.saved", "Сохранено", "Saved");
            LocUtil.Set("ui.newgame", "Сбросить прогресс", "Reset progress");
            LocUtil.Set("ui.shuffle", "Перемешать кучу", "Shuffle the pile");
            LocUtil.Set("ui.shuffling", "Перемешиваем кучу…", "Shuffling the pile…");
            LocUtil.Set("ui.settings", "Настройки", "Settings");
            LocUtil.Set("ui.music", "Музыка", "Music");
            LocUtil.Set("ui.sfx", "Эффекты", "Effects");
            LocUtil.Set("ui.sens_x", "Чувствительность по горизонтали", "Horizontal sensitivity");
            LocUtil.Set("ui.sens_y", "Чувствительность по вертикали", "Vertical sensitivity");
            LocUtil.Set("ui.vibration", "Вибрация", "Vibration");
            LocUtil.Set("ui.lightbar", "Световая панель", "Light Bar");
            LocUtil.Set("ui.graphics", "Графика", "Graphics");
            LocUtil.Set("ui.daily.title", "Ежедневные награды", "Daily Rewards");
            LocUtil.Set("ui.daily.day", "День {0}", "Day {0}");
            LocUtil.Set("ui.daily.sale", "Скидка", "Sale");
            LocUtil.Set("ui.gfx.performance", "Производительность", "Performance");
            LocUtil.Set("ui.gfx.balanced", "Баланс", "Balanced");
            LocUtil.Set("ui.gfx.quality", "Качество", "Quality");
            LocUtil.Set("ui.on", "Вкл", "On");
            LocUtil.Set("ui.off", "Выкл", "Off");
            LocUtil.Set("ui.back", "Назад", "Back");
            LocUtil.Set("ui.language", "Язык", "Language");
            LocUtil.Set("ui.controls", "Управление", "Controls");
            LocUtil.Set("ui.credits", "Авторы", "Credits");
            LocUtil.Set("ctl.move", "Передвижение", "Move");
            LocUtil.Set("ctl.look", "Обзор", "Look around");
            LocUtil.Set("ctl.jump", "Прыжок", "Jump");
            LocUtil.Set("ctl.sprint", "Бег", "Sprint");
            LocUtil.Set("ctl.crouch", "Присед", "Crouch");
            LocUtil.Set("ctl.interact", "Взять", "Take");
            LocUtil.Set("ctl.place", "Поставить на полку или бросить", "Place on a shelf or throw");
            LocUtil.Set("ctl.select", "Выбор предмета в руках", "Select item in hands");
            LocUtil.Set("ctl.wheel_key", "Колесо мыши", "Mouse wheel");
            LocUtil.Set("ctl.mouse_key", "Мышь", "Mouse");
            LocUtil.Set("ctl.ability1", "Поиск совпадений", "Find matches");
            LocUtil.Set("ctl.ability2", "Автосбор совпадений", "Auto-collect");
            LocUtil.Set("ctl.ability3", "Подсветка стеллажа", "Rack highlight");
            LocUtil.Set("ctl.pause", "Пауза", "Pause");
            LocUtil.Set("pad.leftstick", "Левый стик", "Left stick");
            LocUtil.Set("pad.rightstick", "Правый стик", "Right stick");
            LocUtil.Set("pad.leftstickpress", "Левый стик (нажать)", "Left stick (press)");
            LocUtil.Set("pad.rightstickpress", "Правый стик (нажать)", "Right stick (press)");
            LocUtil.Set("pad.dpad", "Крестовина", "D-pad");
            LocUtil.Set("pad.cross", "Крест", "Cross");
            LocUtil.Set("pad.circle", "Круг", "Circle");
            LocUtil.Set("pad.square", "Квадрат", "Square");
            LocUtil.Set("pad.triangle", "Треугольник", "Triangle");
            LocUtil.Set("tut.walk", "{0} — походить", "{0} — walk around");
            LocUtil.Set("tut.walk_touch", "Стик слева — походить", "Left stick — walk around");
            LocUtil.Set("tut.look", "{0} — повертеть камерой", "{0} — look around");
            LocUtil.Set("tut.look_touch", "Правая половина экрана — повертеть камерой", "Right half of the screen — look around");
            LocUtil.Set("tut.take", "{0} — взять любую машинку", "{0} — pick up any car");
            LocUtil.Set("tut.take_touch", "Кнопка «взять» — взять любую машинку", "Take button — pick up any car");
            LocUtil.Set("tut.place", "{0} — поставить на подсвеченный стеллаж", "{0} — place it on the highlighted rack");
            LocUtil.Set("tut.place_touch", "Кнопка «поставить» — подсвеченный стеллаж", "Place button — the highlighted rack");
            LocUtil.Set("ui.hint", "{0} взять · {1} поставить/бросить · {2} выбрать · {3} меню", "{0} take · {1} place/throw · {2} select · {3} menu");
            LocUtil.Set("msg.ability_not_ready", "Способность ещё не готова", "Ability is not ready yet");
            LocUtil.Set("msg.need_item_in_hands", "Возьми что-нибудь в руки", "Take something in your hands");
            LocUtil.Set("msg.collectible_found", "Канистра найдена: {0}/{1}", "Canister found: {0}/{1}");
            LocUtil.Set("msg.crate_found", "Ящик запчастей: +1", "Parts crate: +1");
            LocUtil.Set("msg.no_crates", "Нет ящиков запчастей", "No parts crates");
            LocUtil.Set("msg.special_maxed", "Машина прокачана полностью", "This car is fully upgraded");
            LocUtil.Set("msg.game_complete", "Все полки закрыты. Склад в полном порядке!", "All shelves closed. The warehouse is in perfect order!");
            LocUtil.Set("msg.radio_track", "Радио: {0}/{1}", "Radio: {0}/{1}");
            LocUtil.Set("ui.slot", "Автомат с капсулами", "Capsule Machine");
            LocUtil.Set("ui.spin", "Закинуть · ${0}", "Insert · ${0}");
            LocUtil.Set("ui.slot_remaining", "Капсул осталось: {0}", "Capsules left: {0}");
            LocUtil.Set("ui.slot_empty", "Пусто. Все капсулы разобраны", "Empty. All capsules are gone");
            LocUtil.Set("ui.reels", "Слот-машина", "Slot Machine");
            LocUtil.Set("ui.reels_spin", "Крутить · ${0}", "Spin · ${0}");
            LocUtil.Set("ui.reels_remaining", "Осталось наград: {0}", "Rewards left: {0}");
            LocUtil.Set("ui.reels_empty", "Пусто. Все награды выданы", "Empty. All rewards are out");
            LocUtil.Set("ui.reels_idle", "Каждое вращение даёт награду", "Every spin gives a reward");
            LocUtil.Set("ui.slot_empty_bombs", "Награды закончились. Каждый спин даёт бомбу", "Rewards are out. Every spin drops a bomb");
            LocUtil.Set("ui.slot_bomb", "Бомба!", "Bomb!");
            LocUtil.Set("msg.bomb_spawned", "Из автомата выпала бомба, ищи в куче", "A bomb dropped from the machine, find it in the pile");
            LocUtil.Set("ui.slot_idle", "В каждой капсуле сюрприз. Купить капсулу?", "Every capsule hides a surprise. Buy one?");
            LocUtil.Set("msg.bomb_bonus", "Бонус за взрыв: +${0}", "Blast bonus: +${0}");
            LocUtil.Set("ui.prize_bomb", "Бомба спрятана в куче. Найди её и брось в машинки: ${0} за каждую, что разлетится", "The bomb is hidden in the pile. Find it and throw it at the cars: ${0} for each one sent flying");
            LocUtil.Set("ui.take", "Забрать", "Take");
            LocUtil.Set("ui.prize_title", "Капсула открыта!", "Capsule opened!");
            LocUtil.Set("ui.refund_title", "Сдача!", "Keep the Change!");
            LocUtil.Set("ui.refund_reels", "Прокрутка теперь ${0} вместо ${1}, а ещё из слот-машины выпадают способности. Возвращаем переплату:", "A spin is now ${0} instead of ${1}, and the slot machine can drop abilities. Here's the difference back:");
            LocUtil.Set("ui.refund_capsule", "Капсула теперь ${0} вместо ${1}, а ещё в капсулах попадаются способности. Возвращаем переплату:", "A capsule is now ${0} instead of ${1}, and some hold abilities. Here's the difference back:");
            LocUtil.Set("board.title", "КАК ИГРАТЬ", "HOW TO PLAY");
            LocUtil.Set("board.line1", "Бери машинки из кучи", "Grab cars from the pile");
            LocUtil.Set("board.line2", "Ставь на полку 10 одинаковых, в два ряда", "Put 10 of the same car on a shelf, in two rows");
            LocUtil.Set("board.line3", "Получай ${0} за каждую", "Get ${0} for each one");
            LocUtil.Set("board.line4", "Покупай улучшения и призы в автоматах за спиной!", "Buy upgrades and prizes at the machines behind you!");
            LocUtil.Set("ui.move_title", "Мы переехали!", "We've Moved!");
            LocUtil.Set("ui.move_text", "У магазина новый зал: проходы шире, места больше. Машинки на полках, деньги и улучшения на месте. Перевозим всё остальное.", "The shop has a new hall with wider aisles and more room. Cars on shelves, money and upgrades are right where you left them. We're moving the rest.");
            LocUtil.Set("ui.move_go", "Поехали!", "Let's go!");
            LocUtil.Set("ui.move_done", "Готово! Можно заезжать.", "All done! Come on in.");
            LocUtil.Set("ui.move_line1", "Упаковываем машинки в пупырку…", "Bubble-wrapping the cars…");
            LocUtil.Set("ui.move_line2", "Заливаем топливо в бензовоз…", "Fueling up the tanker…");
            LocUtil.Set("ui.move_line3", "Меняем шины на зимние…", "Switching to winter tires…");
            LocUtil.Set("ui.move_line4", "Прокачиваем тормоза…", "Bleeding the brakes…");
            LocUtil.Set("ui.move_line5", "Ищем ключи от грузовика…", "Looking for the truck keys…");
            LocUtil.Set("ui.move_line6", "Клеим наклейку «Осторожно, хрупкое»…", "Sticking on a \"Fragile\" label…");
            LocUtil.Set("ui.move_line7", "Уговариваем гоночные болиды не обгонять…", "Asking the race cars not to overtake…");
            LocUtil.Set("ui.move_line8", "Пропускаем пожарную машину вперёд…", "Letting the fire truck go first…");
            LocUtil.Set("ui.move_line9", "Протираем фары тряпочкой…", "Polishing the headlights…");
            LocUtil.Set("ui.move_line10", "Пересчитываем колёса. Одно лишнее…", "Counting the wheels. One extra…");
            LocUtil.Set("ui.move_line11", "Паркуем автобус с третьей попытки…", "Parking the bus on the third try…");
            LocUtil.Set("ui.move_line12", "Собираем болтики под стеллажом…", "Picking up bolts from under the rack…");
            LocUtil.Set("ui.newer_title", "Нужна новая версия", "Update Needed");
            LocUtil.Set("ui.newer_text", "Твой прогресс сохранён в более новой версии игры и никуда не делся. Обнови игру или закрой её и открой заново.", "Your progress was saved in a newer version of the game and is safe. Update the game, or close it and open it again.");
            LocUtil.Set("ui.newer_go", "Играть без сохранения", "Play without saving");
            LocUtil.Set("ui.slot_bonus_cd", "откат ×{0}", "cooldown ×{0}");
            LocUtil.Set("ui.slot_bonus_radius", "радиус ×{0}", "radius ×{0}");
            LocUtil.Set("ui.slot_bonus_duration", "действие ×{0}", "duration ×{0}");
            LocUtil.Set("msg.slot_reward", "Выпало: {0}", "You got: {0}");
            LocUtil.Set("msg.register_paid", "Касса: +${0}", "Register: +${0}");
            LocUtil.Set("msg.rotate_device", "Поверните телефон горизонтально", "Rotate your phone to landscape");
        }
    }
}
