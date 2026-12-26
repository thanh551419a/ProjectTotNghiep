using System;

namespace Spike.Meta
{
    public static class SpikeLocalization
    {
        public const string DisplayOptionVietnamese = "TIẾNG VIỆT (VI)";
        public const string DisplayOptionEnglish = "ENGLISH (EN)";

        public static string CurrentLanguageCode =>
            SpikeSettingsService.Instance != null
                ? SpikeSettingsService.Instance.CurrentLanguageCode
                : SpikeSettingsService.LangEn;

        public static bool IsEnglish =>
            SpikeSettingsService.Instance == null || SpikeSettingsService.Instance.IsEnglish;

        public static bool IsVietnamese => !IsEnglish;

        public static string Tr(string vi, string en)
        {
            if (IsEnglish)
            {
                return !string.IsNullOrEmpty(en) ? en : (vi ?? string.Empty);
            }
            return !string.IsNullOrEmpty(vi) ? vi : (en ?? string.Empty);
        }

        public static string FormatLanguageChoiceLabel(string languageCode)
        {
            bool isEn = string.Equals(
                SpikeSettingsService.NormalizeLanguageCode(languageCode),
                SpikeSettingsService.LangEn,
                StringComparison.OrdinalIgnoreCase);
            return isEn ? DisplayOptionEnglish : DisplayOptionVietnamese;
        }

        public static string LanguageFieldLabel => Tr("NGÔN NGỮ", "LANGUAGE");
        public static string SpikeAssistFieldLabel => Tr("HỖ TRỢ ĐẬP BÓNG", "SPIKE ASSIST");
        public static string HomeLabel => Tr("TRANG CHỦ", "HOME");
        public static string StageLabel => Tr("MÀN", "STAGE");
        public static string PlayLabel => Tr("VÀO TRẬN", "PLAY");
        public static string LockedLabel => Tr("ĐÃ KHÓA", "LOCKED");
        public static string TutorialBadgeLabel => Tr("HƯỚNG DẪN", "TUTORIAL");
        public static string CampaignShortLabel => Tr("CHIẾN DỊCH", "PvE");
        public static string PvpArenaShortLabel => Tr("ĐẤU TRƯỜNG", "PvP");
        public static string ScoutLinkLabel => Tr("CHIÊU MỘ ›", "SCOUT ›");

        public static string LocalizeSceneTitle(string rawTitle)
        {
            if (string.IsNullOrWhiteSpace(rawTitle))
            {
                return string.Empty;
            }

            string clean = rawTitle.Trim();
            string upper = clean.ToUpperInvariant();
            switch (upper)
            {
                case "HOME":
                case "TRANG CHỦ":
                    return Tr("TRANG CHỦ", "HOME");
                case "PVE CAMPAIGN":
                case "CAMPAIGN":
                case "CHIẾN DỊCH":
                case "CHIẾN DỊCH PVE":
                    return Tr("CHIẾN DỊCH PVE", "PVE CAMPAIGN");
                case "PVP ARENA":
                case "ARENA":
                case "ĐẤU TRƯỜNG":
                case "ĐẤU TRƯỜNG PVP":
                    return Tr("ĐẤU TRƯỜNG PVP", "PVP ARENA");
                case "SCOUTING":
                case "SHOP & SCOUTING":
                case "RECRUITMENT":
                case "CHIÊU MỘ":
                    return Tr("CHIÊU MỘ", "SCOUTING");
                case "PLAYERS":
                case "ROSTER":
                case "PLAYER MANAGEMENT":
                case "CẦU THỦ":
                case "ĐỘI HÌNH":
                    return Tr("ĐỘI HÌNH", "PLAYERS");
                case "UPGRADE":
                case "PLAYER UPGRADE":
                case "NÂNG CẤP":
                    return Tr("NÂNG CẤP", "UPGRADE");
                case "INVENTORY":
                case "BAG":
                case "VAULT":
                case "INVENTORY VAULT":
                case "TÚI ĐỒ":
                case "KHO ĐỒ":
                    return Tr("KHO ĐỒ", "INVENTORY");
                default:
                    return clean;
            }
        }

        public static string LocalizeStageTitle(StageBaseData stage)
        {
            if (stage == null)
            {
                return string.Empty;
            }

            switch (stage.id)
            {
                case "stage_tut_01":
                    return Tr("Hướng Dẫn: Đỡ Bóng & Thể Lực", "Tutorial: Bump & Stamina");
                case "stage_tut_02":
                    return Tr("Hướng Dẫn: 3 Quỹ Đạo Đập Bóng", "Tutorial: 3 Spike Trajectories");
                case "stage_tut_03":
                    return Tr("Hướng Dẫn: Nhảy Đập & Điểm Ngọt", "Tutorial: Jump Spike & Sweet Spot");
                case "stage_01":
                    return Tr("Khởi Động Nhà Thi Đấu Quận", stage.title);
                case "stage_02":
                    return Tr("Thử Thách Đấu Trường Thành Phố", stage.title);
                case "stage_03":
                    return Tr("Vòng Loại Cấp Tỉnh", stage.title);
                case "stage_04":
                    return Tr("Tứ Kết Khu Vực", stage.title);
                case "stage_05":
                    return Tr("Trại Huấn Luyện Không Chiến", stage.title);
                case "stage_06":
                    return Tr("Bán Kết Quốc Gia", stage.title);
                case "stage_07":
                    return Tr("Đại Hội Toàn Quốc", stage.title);
                case "stage_08":
                    return Tr("Chung Kết Đỉnh Cao Thế Giới", stage.title);
                default:
                    return stage.title ?? string.Empty;
            }
        }

        public static string LocalizeDifficulty(string difficulty)
        {
            if (string.IsNullOrWhiteSpace(difficulty))
            {
                return Tr("THƯỜNG", "NORMAL");
            }

            string d = difficulty.Trim().ToLowerInvariant();
            if (d.Contains("tutorial"))
            {
                return Tr("HƯỚNG DẪN", "TUTORIAL");
            }
            if (d.Contains("easy"))
            {
                return Tr("DỄ", "EASY");
            }
            if (d.Contains("medium") || d.Contains("normal"))
            {
                return Tr("VỪA", "MEDIUM");
            }
            if (d.Contains("hard"))
            {
                return Tr("KHÓ", "HARD");
            }
            return difficulty.Trim().ToUpperInvariant();
        }

        public static string LocalizeEnvironment(string environment)
        {
            if (string.IsNullOrWhiteSpace(environment))
            {
                return string.Empty;
            }

            string e = environment.Trim().ToLowerInvariant();
            if (e == "gym")
            {
                return Tr("NHÀ THI ĐẤU", "GYM");
            }
            if (e == "stadium")
            {
                return Tr("SÂN VẬN ĐỘNG", "STADIUM");
            }
            return environment.Trim().ToUpperInvariant();
        }

        public static string LocalizeClassFullLabel(string classCode, string fallbackLabel)
        {
            if (IsEnglish && !string.IsNullOrEmpty(fallbackLabel))
            {
                return fallbackLabel;
            }

            string c = (classCode ?? string.Empty).Trim().ToUpperInvariant();
            switch (c)
            {
                case "WS":
                    return Tr("CHỦ CÔNG", fallbackLabel ?? "WING SPIKER");
                case "MB":
                    return Tr("CHẮN GIỮA", fallbackLabel ?? "MIDDLE BLOCKER");
                case "SE":
                    return Tr("CHUYỀN HAI", fallbackLabel ?? "SETTER");
                default:
                    return fallbackLabel ?? classCode ?? string.Empty;
            }
        }

        public static string LocalizeStatShortLabel(int statIndex)
        {
            switch (statIndex)
            {
                case 0: return Tr("CÔNG", "ATK");
                case 1: return Tr("THỦ", "DEF");
                case 2: return Tr("TỐC", "SPD");
                case 3: return Tr("NHẢY", "JMP");
                default: return string.Empty;
            }
        }

        public static string FormatOverallBadge(int overall) =>
            IsEnglish ? $"OVR {overall}" : $"TỔNG {overall}";

        public static string FormatLevelTag(int level) =>
            IsEnglish ? $"LV.{level:00}" : $"CẤP {level:00}";

        public static string LocalizeAthleteDisplayName(string rawName)
        {
            if (string.IsNullOrWhiteSpace(rawName))
            {
                return string.Empty;
            }

            string clean = rawName.Trim();
            string upper = clean.ToUpperInvariant();

            // Always restore proper UTF-8 Vietnamese diacritics for Vietnamese national roster & PvP rival names in both VI and EN
            switch (upper)
            {
                case "PHAN CONG DUC": return "PHAN CÔNG ĐỨC";
                case "TRINH DUY PHUC": return "TRỊNH DUY PHÚC";
                case "HUYNH TRUNG TRUC": return "HUỲNH TRUNG TRỰC";
                case "TRUONG THE KHAI": return "TRƯƠNG THẾ KHẢI";
                case "TRAN MINH DUC": return "TRẦN MINH ĐỨC";
                case "GIANG VAN DUC": return "GIANG VĂN ĐỨC";
                case "PHAM QUOC DU": return "PHẠM QUỐC DƯ";
                case "TU THANH THUAN": return "TỪ THANH THUẬN";
                case "DINH VAN DUY": return "ĐINH VĂN DUY";
                case "TRAN DUY TUYEN": return "TRẦN DUY TUYẾN";
                case "NGUYEN VAN QUOC DUY": return "NGUYỄN VĂN QUỐC DUY";
                case "NGUYEN NGOC THUAN": return "NGUYỄN NGỌC THUẬN";
            }

            if (IsEnglish)
            {
                return clean;
            }

            switch (upper)
            {
                case "EMPEROR RYUJI":
                    return "HOÀNG ĐẾ RYUJI";
                case "PHANTOM ACE":
                    return "ẢO ẢNH CHỦ LỰC";
                case "CRIMSON WALL":
                    return "BỨC TƯỜNG ĐỎ";
                case "SKY JUMPER":
                    return "PHI ƯNG KHÔNG CHIẾN";
                case "GALE WING":
                    return "CÁNH CHIM CUỒNG PHONG";
                case "IRON LIBERO":
                    return "THỦ LĨNH THÉP";
                case "STREET SETTER":
                    return "CHUYỀN HAI ĐƯỜNG PHỐ";
                case "ROOKIE BLOCKER":
                    return "TÂN BINH CHẮN BÓNG";
                case "COACH TANAKA":
                    return "HLV TANAKA";
                case "SETTER BOT":
                    return "MÁY CHUYỀN HAI";
                case "BLOCKER BOT":
                    return "MÁY CHẮN BÓNG";
                case "TUTORIAL BOT":
                case "COACH BOT":
                case "TUTORIAL":
                    return "HLV HƯỚNG DẪN";
                case "OPPONENT":
                case "RIVAL":
                    return "ĐỐI THỦ";
                case "PLAYER":
                    return "BẠN";
                default:
                    return clean;
            }
        }
    }
}
