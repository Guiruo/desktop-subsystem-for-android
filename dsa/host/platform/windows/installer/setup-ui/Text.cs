using System;
using System.Globalization;
using Pixel.Settings.Core;

namespace Pixel.Setup
{
    /// <summary>The words on the setup screens, in the user's display language: one of Pixel's
    /// fourteen interface languages, picked as the settings app picks it (Traditional Chinese
    /// for zh-Hant, zh-TW, zh-HK and zh-MO, Simplified for the rest of Chinese, Brazilian
    /// Portuguese for every Portuguese), and English for any other. Android, Pixel, the product
    /// name and the commands are never translated.
    ///
    /// Each text is given in every language, in this order: English, Korean, Japanese,
    /// Simplified Chinese, Traditional Chinese, Spanish, French, German, Brazilian Portuguese,
    /// Russian, Italian, Vietnamese, Indonesian, Turkish.</summary>
    internal static class Text
    {
        /// <summary>The language the screens are in, from the user's display language.
        /// This fork defaults to Simplified Chinese: a display language Pixel has no texts
        /// for gets Chinese instead of English. English itself stays English, and every
        /// other supported language is shown as before.</summary>
        internal static UiLanguage Language { get; set; } = DefaultLanguage();

        private static UiLanguage DefaultLanguage()
        {
            var resolved = UiLanguage.Resolve(CultureInfo.CurrentUICulture);
            if (resolved == UiLanguage.English &&
                !CultureInfo.CurrentUICulture.Name.StartsWith("en", StringComparison.OrdinalIgnoreCase))
            {
                return UiLanguage.ChineseSimplified;
            }

            return resolved;
        }

        private static string Pick(string en, string ko, string ja, string zhCN, string zhTW, string es, string fr,
            string de, string ptBR, string ru, string it, string vi, string id, string tr)
        {
            var language = Language;
            if (language == UiLanguage.Korean) return ko;
            if (language == UiLanguage.Japanese) return ja;
            if (language == UiLanguage.ChineseSimplified) return zhCN;
            if (language == UiLanguage.ChineseTraditional) return zhTW;
            if (language == UiLanguage.Spanish) return es;
            if (language == UiLanguage.French) return fr;
            if (language == UiLanguage.German) return de;
            if (language == UiLanguage.PortugueseBrazil) return ptBR;
            if (language == UiLanguage.Russian) return ru;
            if (language == UiLanguage.Italian) return it;
            if (language == UiLanguage.Vietnamese) return vi;
            if (language == UiLanguage.Indonesian) return id;
            if (language == UiLanguage.Turkish) return tr;
            return en;
        }

        public static string Caption => Pick(
            "归若的Pixel For Windows Setup",
            "归若的Pixel For Windows 설치",
            "归若的Pixel For Windows セットアップ",
            "归若的Pixel For Windows 安装程序",
            "归若的Pixel For Windows 安裝程式",
            "Instalación de 归若的Pixel For Windows",
            "Installation de 归若的Pixel For Windows",
            "归若的Pixel For Windows Setup",
            "Instalação do 归若的Pixel For Windows",
            "Установка 归若的Pixel For Windows",
            "Installazione di 归若的Pixel For Windows",
            "Cài đặt 归若的Pixel For Windows",
            "Penyiapan 归若的Pixel For Windows",
            "归若的Pixel For Windows Kurulumu");
        public const string Title = "归若的Pixel For Windows";

        /// <summary>The name the window and the hero show, in every language.</summary>
        public static string DisplayName => Title;

        /// <summary>The window's caption: the display name alone in Simplified Chinese,
        /// the localized setup caption in every other language.</summary>
        public static string WindowCaption =>
            Language == UiLanguage.ChineseSimplified ? DisplayName : Caption;

        public const string Publisher = "归若的Pixel For Windows";
        public const string Architecture = "x64";
        public static string VersionChip => Pick(
            "Version {0}",
            "버전 {0}",
            "バージョン {0}",
            "版本 {0}",
            "版本 {0}",
            "Versión {0}",
            "Version {0}",
            "Version {0}",
            "Versão {0}",
            "Версия {0}",
            "Versione {0}",
            "Phiên bản {0}",
            "Versi {0}",
            "Sürüm {0}");
        public const string AndroidChip = "Android {0}";
        /// <summary>The chip of a preset setup (a17, a16): the Android it installs and keeps.</summary>
        public static string AndroidChipPinned => Pick(
            "Android {0} (fixed)",
            "Android {0} 고정",
            "Android {0} (固定)",
            "Android {0}（固定）",
            "Android {0}（固定）",
            "Android {0} (fijo)",
            "Android {0} (fixe)",
            "Android {0} (fest)",
            "Android {0} (fixo)",
            "Android {0} (закреплено)",
            "Android {0} (fisso)",
            "Android {0} (cố định)",
            "Android {0} (tetap)",
            "Android {0} (sabit)");
        public static string Logo => Pick(
            "归若的Pixel For Windows logo",
            "归若的Pixel For Windows 로고",
            "归若的Pixel For Windows のロゴ",
            "归若的Pixel For Windows 徽标",
            "归若的Pixel For Windows 標誌",
            "Logotipo de 归若的Pixel For Windows",
            "Logo de 归若的Pixel For Windows",
            "Logo von 归若的Pixel For Windows",
            "Logotipo do 归若的Pixel For Windows",
            "Логотип 归若的Pixel For Windows",
            "Logo di 归若的Pixel For Windows",
            "Biểu trưng 归若的Pixel For Windows",
            "Logo 归若的Pixel For Windows",
            "归若的Pixel For Windows logosu");

        public static string InstallText => Pick(
            "Run Android apps in their own windows on your desktop. Setup installs the Pixel service and downloads Android (about 1.8 GB).",
            "Android 앱을 데스크톱에서 각자의 창으로 실행합니다. 설치 프로그램이 Pixel 서비스를 설치하고 Android를 내려받습니다(약 1.8GB).",
            "Android アプリをデスクトップ上でそれぞれのウィンドウで実行します。セットアップは Pixel サービスをインストールし、Android をダウンロードします (約 1.8 GB)。",
            "在桌面上以各自独立的窗口运行 Android 应用。安装程序会安装 Pixel 服务并下载 Android（约 1.8 GB）。",
            "在桌面上以各自的視窗執行 Android 應用程式。安裝程式會安裝 Pixel 服務並下載 Android (約 1.8 GB)。",
            "Ejecute aplicaciones de Android en sus propias ventanas en el escritorio. El programa de instalación instala el servicio Pixel y descarga Android (unos 1,8 GB).",
            "Exécutez les applications Android dans leurs propres fenêtres sur votre bureau. Le programme d'installation installe le service Pixel et télécharge Android (environ 1,8 Go).",
            "Führen Sie Android-Apps in eigenen Fenstern auf Ihrem Desktop aus. Das Setup installiert den Pixel-Dienst und lädt Android herunter (etwa 1,8 GB).",
            "Execute apps Android em janelas próprias na sua área de trabalho. A instalação instala o serviço do Pixel e baixa o Android (cerca de 1,8 GB).",
            "Запускайте приложения Android в отдельных окнах на рабочем столе. Программа установки устанавливает службу Pixel и скачивает Android (около 1,8 ГБ).",
            "Esegui le app Android nelle loro finestre sul desktop. Il programma di installazione installa il servizio Pixel e scarica Android (circa 1,8 GB).",
            "Chạy ứng dụng Android trong cửa sổ riêng trên màn hình nền. Trình cài đặt sẽ cài dịch vụ Pixel và tải xuống Android (khoảng 1,8 GB).",
            "Jalankan aplikasi Android di jendelanya sendiri di desktop Anda. Penyiapan memasang layanan Pixel dan mengunduh Android (sekitar 1,8 GB).",
            "Android uygulamalarını masaüstünüzde kendi pencerelerinde çalıştırın. Kurulum, Pixel hizmetini yükler ve Android'i indirir (yaklaşık 1,8 GB).");
        public static string InstallTextBundledImage => Pick(
            "Run Android apps in their own windows on your desktop. Setup installs the Pixel service and Android.",
            "Android 앱을 데스크톱에서 각자의 창으로 실행합니다. 설치 프로그램이 Pixel 서비스와 Android를 설치합니다.",
            "Android アプリをデスクトップ上でそれぞれのウィンドウで実行します。セットアップは Pixel サービスと Android をインストールします。",
            "在桌面上以各自独立的窗口运行 Android 应用。安装程序会安装 Pixel 服务和 Android。",
            "在桌面上以各自的視窗執行 Android 應用程式。安裝程式會安裝 Pixel 服務和 Android。",
            "Ejecute aplicaciones de Android en sus propias ventanas en el escritorio. El programa de instalación instala el servicio Pixel y Android.",
            "Exécutez les applications Android dans leurs propres fenêtres sur votre bureau. Le programme d'installation installe le service Pixel et Android.",
            "Führen Sie Android-Apps in eigenen Fenstern auf Ihrem Desktop aus. Das Setup installiert den Pixel-Dienst und Android.",
            "Execute apps Android em janelas próprias na sua área de trabalho. A instalação instala o serviço do Pixel e o Android.",
            "Запускайте приложения Android в отдельных окнах на рабочем столе. Программа установки устанавливает службу Pixel и Android.",
            "Esegui le app Android nelle loro finestre sul desktop. Il programma di installazione installa il servizio Pixel e Android.",
            "Chạy ứng dụng Android trong cửa sổ riêng trên màn hình nền. Trình cài đặt sẽ cài dịch vụ Pixel và Android.",
            "Jalankan aplikasi Android di jendelanya sendiri di desktop Anda. Penyiapan memasang layanan Pixel dan Android.",
            "Android uygulamalarını masaüstünüzde kendi pencerelerinde çalıştırın. Kurulum, Pixel hizmetini ve Android'i yükler.");
        public static string LocationHeader => Pick(
            "Install location",
            "설치 위치",
            "インストール先",
            "安装位置",
            "安裝位置",
            "Ubicación de instalación",
            "Emplacement d'installation",
            "Installationsort",
            "Local de instalação",
            "Расположение установки",
            "Percorso di installazione",
            "Vị trí cài đặt",
            "Lokasi pemasangan",
            "Yükleme konumu");
        public static string LocationData => Pick(
            "Android images in {0}",
            "Android 이미지 위치: {0}",
            "Android イメージの場所: {0}",
            "Android 镜像位置：{0}",
            "Android 映像位置：{0}",
            "Imágenes de Android en {0}",
            "Images Android dans {0}",
            "Android-Images in {0}",
            "Imagens do Android em {0}",
            "Образы Android: {0}",
            "Immagini di Android in {0}",
            "Ảnh hệ thống Android tại {0}",
            "Image Android di {0}",
            "Android görüntüleri: {0}");
        public static string ChangeButton => Pick(
            "Change",
            "변경",
            "変更",
            "更改",
            "變更",
            "Cambiar",
            "Modifier",
            "Ändern",
            "Alterar",
            "Изменить",
            "Cambia",
            "Thay đổi",
            "Ubah",
            "Değiştir");
        public static string LegalBefore => Pick(
            "By installing, you agree to the ",
            "설치하면 ",
            "インストールすると、",
            "安装即表示你同意 ",
            "安裝即表示您同意 ",
            "Al instalar, acepta la ",
            "En installant, vous acceptez la ",
            "Mit der Installation stimmen Sie der ",
            "Ao instalar, você concorda com a ",
            "Устанавливая программу, вы принимаете условия ",
            "Installando, accetti la ",
            "Khi cài đặt, bạn đồng ý với ",
            "Dengan memasang, Anda menyetujui ",
            "Yükleyerek ");
        public const string LegalLink = "Apache License 2.0";
        public static string LegalAfter => Pick(
            ". Pixel is an independent open-source project. It is not affiliated with, " +
            "endorsed by or sponsored by Microsoft or Google. Android is a trademark of Google LLC.",
            "에 동의하게 됩니다. Pixel는 독립 오픈 소스 프로젝트이며 Microsoft나 Google과 " +
            "제휴하거나 그 보증이나 후원을 받지 않습니다. Android는 Google LLC의 상표입니다.",
            " に同意したことになります。Pixel は独立したオープンソース プロジェクトです。" +
            "Microsoft および Google とは提携しておらず、両社による承認や後援も受けていません。Android は Google LLC の商標です。",
            "。Pixel 是一个独立的开源项目，与 Microsoft、Google 没有关联，也未获得二者的认可或赞助。Android 是 Google LLC 的商标。",
            "。Pixel 是獨立的開放原始碼專案，與 Microsoft 或 Google 沒有任何關聯，也未獲得其背書或贊助。" +
            "Android 是 Google LLC 的商標。",
            ". Pixel es un proyecto independiente de código abierto. No está afiliado a Microsoft ni a Google, " +
            "ni cuenta con su respaldo o patrocinio. Android es una marca comercial de Google LLC.",
            ". Pixel est un projet open source indépendant. Il n'est ni affilié à Microsoft ou à Google, " +
            "ni approuvé ou parrainé par eux. Android est une marque de Google LLC.",
            " zu. Pixel ist ein unabhängiges Open-Source-Projekt. Es steht in keiner Verbindung zu Microsoft " +
            "oder Google und wird von ihnen weder unterstützt noch gesponsert. Android ist eine Marke von Google LLC.",
            ". O Pixel é um projeto de código aberto independente. Ele não é afiliado à Microsoft nem ao Google, " +
            "nem endossado ou patrocinado por eles. Android é uma marca registrada da Google LLC.",
            ". Pixel является независимым проектом с открытым исходным кодом. Он не связан с Microsoft или Google, " +
            "не одобрен и не спонсируется ими. Android является товарным знаком Google LLC.",
            ". Pixel è un progetto open source indipendente. Non è affiliato a Microsoft o Google, " +
            "né approvato o sponsorizzato da loro. Android è un marchio di Google LLC.",
            ". Pixel là một dự án mã nguồn mở độc lập. Pixel không liên kết với Microsoft hay Google, " +
            "và không được hai công ty này xác nhận hoặc tài trợ. Android là nhãn hiệu của Google LLC.",
            ". Pixel adalah proyek sumber terbuka yang independen. Pixel tidak berafiliasi dengan, tidak didukung oleh, " +
            "dan tidak disponsori oleh Microsoft maupun Google. Android adalah merek dagang Google LLC.",
            "'ı kabul etmiş olursunuz. Pixel bağımsız bir açık kaynak projesidir. Microsoft veya Google ile bağlantılı " +
            "değildir, onlar tarafından onaylanmamış ve desteklenmemektedir. Android, Google LLC'nin ticari markasıdır.");
        public const string LicenseUrl = "https://www.apache.org/licenses/LICENSE-2.0";

        public static string OptionsHeader => LocationHeader;
        public static string OptionsProgramLabel => Pick(
            "Program folder",
            "프로그램 폴더",
            "プログラム フォルダー",
            "程序文件夹",
            "程式資料夾",
            "Carpeta del programa",
            "Dossier du programme",
            "Programmordner",
            "Pasta do programa",
            "Папка программы",
            "Cartella del programma",
            "Thư mục chương trình",
            "Folder program",
            "Program klasörü");
        public static string OptionsDataLabel => Pick(
            "Folder for the Android images, settings and logs",
            "Android 이미지, 설정, 로그를 둘 폴더",
            "Android のイメージ、設定、ログを置くフォルダー",
            "存放 Android 镜像、设置和日志的文件夹",
            "存放 Android 映像、設定和記錄的資料夾",
            "Carpeta para las imágenes, la configuración y los registros de Android",
            "Dossier des images, des paramètres et des journaux d'Android",
            "Ordner für die Android-Images, Einstellungen und Protokolle",
            "Pasta para as imagens, configurações e logs do Android",
            "Папка для образов, параметров и журналов Android",
            "Cartella per le immagini, le impostazioni e i log di Android",
            "Thư mục chứa ảnh hệ thống, cài đặt và nhật ký của Android",
            "Folder untuk image, pengaturan, dan log Android",
            "Android görüntüleri, ayarları ve günlükleri için klasör");
        public static string OptionsDataNote => Pick(
            "Each user's Android data is kept in their own profile, under AppData\\Local\\Pixel.",
            "사용자마다 Android 데이터는 각자의 프로필 아래 AppData\\Local\\Pixel에 보관됩니다.",
            "各ユーザーの Android データは、そのユーザーのプロファイルの AppData\\Local\\Pixel に保存されます。",
            "每个用户的 Android 数据保存在各自的用户配置文件中，位于 AppData\\Local\\Pixel 下。",
            "每位使用者的 Android 資料保存在其設定檔的 AppData\\Local\\Pixel 下。",
            "Los datos de Android de cada usuario se guardan en su propio perfil, en AppData\\Local\\Pixel.",
            "Les données Android de chaque utilisateur sont conservées dans son propre profil, sous AppData\\Local\\Pixel.",
            "Die Android-Daten jedes Benutzers liegen in seinem eigenen Profil unter AppData\\Local\\Pixel.",
            "Os dados do Android de cada usuário ficam no próprio perfil, em AppData\\Local\\Pixel.",
            "Данные Android каждого пользователя хранятся в его собственном профиле, в папке AppData\\Local\\Pixel.",
            "I dati di Android di ogni utente sono conservati nel suo profilo, in AppData\\Local\\Pixel.",
            "Dữ liệu Android của từng người dùng được lưu trong hồ sơ riêng của họ, tại AppData\\Local\\Pixel.",
            "Data Android setiap pengguna disimpan di profilnya sendiri, di AppData\\Local\\Pixel.",
            "Her kullanıcının Android verileri kendi profilinde, AppData\\Local\\Pixel altında tutulur.");
        public static string OptionsInvalid => Pick(
            "Choose a full path, such as C:\\Program Files\\Pixel.",
            "C:\\Program Files\\Pixel처럼 전체 경로를 고르세요.",
            "C:\\Program Files\\Pixel のような完全なパスを選んでください。",
            "请选择完整路径，例如 C:\\Program Files\\Pixel。",
            "請選擇完整路徑，例如 C:\\Program Files\\Pixel。",
            "Elija una ruta completa, como C:\\Program Files\\Pixel.",
            "Choisissez un chemin complet, par exemple C:\\Program Files\\Pixel.",
            "Wählen Sie einen vollständigen Pfad, etwa C:\\Program Files\\Pixel.",
            "Escolha um caminho completo, como C:\\Program Files\\Pixel.",
            "Выберите полный путь, например C:\\Program Files\\Pixel.",
            "Scegli un percorso completo, ad esempio C:\\Program Files\\Pixel.",
            "Hãy chọn đường dẫn đầy đủ, chẳng hạn C:\\Program Files\\Pixel.",
            "Pilih jalur lengkap, misalnya C:\\Program Files\\Pixel.",
            "C:\\Program Files\\Pixel gibi tam bir yol seçin.");
        public static string BrowseButton => Pick(
            "Browse",
            "찾아보기",
            "参照",
            "浏览",
            "瀏覽",
            "Examinar",
            "Parcourir",
            "Durchsuchen",
            "Procurar",
            "Обзор",
            "Sfoglia",
            "Duyệt",
            "Telusuri",
            "Gözat");
        public static string BrowseProgramTitle => Pick(
            "Choose the program folder",
            "프로그램 폴더 선택",
            "プログラム フォルダーの選択",
            "选择程序文件夹",
            "選擇程式資料夾",
            "Elija la carpeta del programa",
            "Choisissez le dossier du programme",
            "Programmordner auswählen",
            "Escolha a pasta do programa",
            "Выберите папку программы",
            "Scegli la cartella del programma",
            "Chọn thư mục chương trình",
            "Pilih folder program",
            "Program klasörünü seçin");
        public static string BrowseDataTitle => Pick(
            "Choose the folder for the Android images, settings and logs",
            "Android 이미지, 설정, 로그를 둘 폴더 선택",
            "Android のイメージ、設定、ログを置くフォルダーの選択",
            "选择存放 Android 镜像、设置和日志的文件夹",
            "選擇存放 Android 映像、設定和記錄的資料夾",
            "Elija la carpeta para las imágenes, la configuración y los registros de Android",
            "Choisissez le dossier des images, des paramètres et des journaux d'Android",
            "Ordner für die Android-Images, Einstellungen und Protokolle auswählen",
            "Escolha a pasta para as imagens, configurações e logs do Android",
            "Выберите папку для образов, параметров и журналов Android",
            "Scegli la cartella per le immagini, le impostazioni e i log di Android",
            "Chọn thư mục chứa ảnh hệ thống, cài đặt và nhật ký của Android",
            "Pilih folder untuk image, pengaturan, dan log Android",
            "Android görüntüleri, ayarları ve günlükleri için klasörü seçin");

        public static string ModifyText => Pick(
            "归若的Pixel For Windows is installed. Repair puts back missing or damaged files. Uninstall removes the program and the downloaded Android images, and keeps each user's Android data.",
            "归若的Pixel For Windows가 설치되어 있습니다. 복구하면 없어지거나 손상된 파일을 되돌립니다. 제거하면 프로그램과 내려받은 Android 이미지를 지우고, 사용자마다의 Android 데이터는 남깁니다.",
            "归若的Pixel For Windows はインストールされています。[修復] は、見つからないファイルや破損したファイルを元に戻します。[アンインストール] は、プログラムとダウンロードした Android イメージを削除し、各ユーザーの Android データは残します。",
            "归若的Pixel For Windows 已安装。“修复”会恢复缺失或损坏的文件。“卸载”会删除程序和已下载的 Android 镜像，并保留每个用户的 Android 数据。",
            "归若的Pixel For Windows 已安裝。「修復」會還原遺失或損毀的檔案。「解除安裝」會移除程式和已下載的 Android 映像，並保留每位使用者的 Android 資料。",
            "归若的Pixel For Windows está instalado. Reparar restaura los archivos que faltan o están dañados. Desinstalar quita el programa y las imágenes de Android descargadas, y conserva los datos de Android de cada usuario.",
            "归若的Pixel For Windows est installé. Réparer remet en place les fichiers manquants ou endommagés. Désinstaller supprime le programme et les images Android téléchargées, et conserve les données Android de chaque utilisateur.",
            "归若的Pixel For Windows ist installiert. „Reparieren“ stellt fehlende oder beschädigte Dateien wieder her. „Deinstallieren“ entfernt das Programm und die heruntergeladenen Android-Images und behält die Android-Daten jedes Benutzers.",
            "O 归若的Pixel For Windows está instalado. Reparar restaura arquivos ausentes ou danificados. Desinstalar remove o programa e as imagens do Android baixadas, e mantém os dados do Android de cada usuário.",
            "归若的Pixel For Windows установлен. «Восстановить» возвращает отсутствующие или повреждённые файлы. «Удалить» удаляет программу и скачанные образы Android, но сохраняет данные Android каждого пользователя.",
            "归若的Pixel For Windows è installato. Ripara ripristina i file mancanti o danneggiati. Disinstalla rimuove il programma e le immagini di Android scaricate, e mantiene i dati di Android di ogni utente.",
            "归若的Pixel For Windows đã được cài đặt. Sửa chữa sẽ khôi phục các tệp bị thiếu hoặc bị hỏng. Gỡ cài đặt sẽ xóa chương trình và các ảnh hệ thống Android đã tải xuống, nhưng giữ lại dữ liệu Android của từng người dùng.",
            "归若的Pixel For Windows sudah terpasang. Perbaiki mengembalikan file yang hilang atau rusak. Copot pemasangan menghapus program dan image Android yang diunduh, serta menyimpan data Android setiap pengguna.",
            "归若的Pixel For Windows yüklü. Onar, eksik veya hasarlı dosyaları geri getirir. Kaldır, programı ve indirilen Android görüntülerini kaldırır; her kullanıcının Android verilerini korur.");
        public static string InstalledLocation => Pick(
            "Installed in {0}",
            "설치 위치: {0}",
            "インストール先: {0}",
            "安装位置：{0}",
            "安裝位置：{0}",
            "Instalado en {0}",
            "Installé dans {0}",
            "Installiert in {0}",
            "Instalado em {0}",
            "Установлено в {0}",
            "Installato in {0}",
            "Đã cài đặt tại {0}",
            "Terpasang di {0}",
            "Yükleme konumu: {0}");

        // The migration screen, shown when an old DSA installation is found. Simplified
        // and Traditional Chinese and English are written out; the other languages show
        // the English until they are translated.
        public static string MigrationHeader => Pick(
            "Migrate your Android data",
            "Migrate your Android data",
            "Migrate your Android data",
            "迁移你的 Android 数据",
            "遷移你的 Android 資料",
            "Migrate your Android data",
            "Migrate your Android data",
            "Migrate your Android data",
            "Migrate your Android data",
            "Migrate your Android data",
            "Migrate your Android data",
            "Migrate your Android data",
            "Migrate your Android data",
            "Migrate your Android data");
        public static string MigrationText => Pick(
            "An earlier DSA installation was found on this computer. Setup can move its Android images, settings and each user's Android disk into Pixel's folders, verify the copies, and stop the old service, so the two never reach for the same data. The old copy is kept until the move is verified; if anything fails, nothing is deleted and the installation stops. You can uninstall the old product afterwards.",
            "An earlier DSA installation was found on this computer. Setup can move its Android images, settings and each user's Android disk into Pixel's folders, verify the copies, and stop the old service, so the two never reach for the same data. The old copy is kept until the move is verified; if anything fails, nothing is deleted and the installation stops. You can uninstall the old product afterwards.",
            "An earlier DSA installation was found on this computer. Setup can move its Android images, settings and each user's Android disk into Pixel's folders, verify the copies, and stop the old service, so the two never reach for the same data. The old copy is kept until the move is verified; if anything fails, nothing is deleted and the installation stops. You can uninstall the old product afterwards.",
            "在这台电脑上发现了旧版 DSA。安装程序可以把它的 Android 镜像、设置和每个用户的 Android 磁盘移到 Pixel 的文件夹，校验复制结果，并停用旧服务，避免两个子系统同时使用同一份数据。迁移校验完成前旧数据不会删除；任何一步失败都不会删数据，安装也会中止。之后你可以再卸载旧版。",
            "在這台電腦上發現了舊版 DSA。安裝程式可以把它的 Android 映像、設定和每位使用者的 Android 磁碟移到 Pixel 的資料夾，校驗複製結果，並停用舊服務，避免兩個子系統同時使用同一份資料。遷移校驗完成前舊資料不會刪除；任何一步失敗都不會刪資料，安裝也會中止。之後你可以再解除安裝舊版。",
            "An earlier DSA installation was found on this computer. Setup can move its Android images, settings and each user's Android disk into Pixel's folders, verify the copies, and stop the old service, so the two never reach for the same data. The old copy is kept until the move is verified; if anything fails, nothing is deleted and the installation stops. You can uninstall the old product afterwards.",
            "An earlier DSA installation was found on this computer. Setup can move its Android images, settings and each user's Android disk into Pixel's folders, verify the copies, and stop the old service, so the two never reach for the same data. The old copy is kept until the move is verified; if anything fails, nothing is deleted and the installation stops. You can uninstall the old product afterwards.",
            "An earlier DSA installation was found on this computer. Setup can move its Android images, settings and each user's Android disk into Pixel's folders, verify the copies, and stop the old service, so the two never reach for the same data. The old copy is kept until the move is verified; if anything fails, nothing is deleted and the installation stops. You can uninstall the old product afterwards.",
            "An earlier DSA installation was found on this computer. Setup can move its Android images, settings and each user's Android disk into Pixel's folders, verify the copies, and stop the old service, so the two never reach for the same data. The old copy is kept until the move is verified; if anything fails, nothing is deleted and the installation stops. You can uninstall the old product afterwards.",
            "An earlier DSA installation was found on this computer. Setup can move its Android images, settings and each user's Android disk into Pixel's folders, verify the copies, and stop the old service, so the two never reach for the same data. The old copy is kept until the move is verified; if anything fails, nothing is deleted and the installation stops. You can uninstall the old product afterwards.",
            "An earlier DSA installation was found on this computer. Setup can move its Android images, settings and each user's Android disk into Pixel's folders, verify the copies, and stop the old service, so the two never reach for the same data. The old copy is kept until the move is verified; if anything fails, nothing is deleted and the installation stops. You can uninstall the old product afterwards.",
            "An earlier DSA installation was found on this computer. Setup can move its Android images, settings and each user's Android disk into Pixel's folders, verify the copies, and stop the old service, so the two never reach for the same data. The old copy is kept until the move is verified; if anything fails, nothing is deleted and the installation stops. You can uninstall the old product afterwards.",
            "An earlier DSA installation was found on this computer. Setup can move its Android images, settings and each user's Android disk into Pixel's folders, verify the copies, and stop the old service, so the two never reach for the same data. The old copy is kept until the move is verified; if anything fails, nothing is deleted and the installation stops. You can uninstall the old product afterwards.",
            "An earlier DSA installation was found on this computer. Setup can move its Android images, settings and each user's Android disk into Pixel's folders, verify the copies, and stop the old service, so the two never reach for the same data. The old copy is kept until the move is verified; if anything fails, nothing is deleted and the installation stops. You can uninstall the old product afterwards.");
        public static string MigrateButton => Pick(
            "Migrate and install",
            "Migrate and install",
            "Migrate and install",
            "迁移并安装",
            "遷移並安裝",
            "Migrate and install",
            "Migrate and install",
            "Migrate and install",
            "Migrate and install",
            "Migrate and install",
            "Migrate and install",
            "Migrate and install",
            "Migrate and install",
            "Migrate and install");
        public static string SkipMigrationButton => Pick(
            "Install without migrating",
            "Install without migrating",
            "Install without migrating",
            "不迁移，直接安装",
            "不遷移，直接安裝",
            "Install without migrating",
            "Install without migrating",
            "Install without migrating",
            "Install without migrating",
            "Install without migrating",
            "Install without migrating",
            "Install without migrating",
            "Install without migrating",
            "Install without migrating");

        public static string ProgressInstall => Pick(
            "Installing",
            "설치하는 중",
            "インストールしています",
            "正在安装",
            "正在安裝",
            "Instalando",
            "Installation en cours",
            "Wird installiert",
            "Instalando",
            "Установка",
            "Installazione in corso",
            "Đang cài đặt",
            "Memasang",
            "Yükleniyor");
        public static string ProgressRepair => Pick(
            "Repairing",
            "복구하는 중",
            "修復しています",
            "正在修复",
            "正在修復",
            "Reparando",
            "Réparation en cours",
            "Wird repariert",
            "Reparando",
            "Восстановление",
            "Riparazione in corso",
            "Đang sửa chữa",
            "Memperbaiki",
            "Onarılıyor");
        public static string ProgressUninstall => Pick(
            "Uninstalling",
            "제거하는 중",
            "アンインストールしています",
            "正在卸载",
            "正在解除安裝",
            "Desinstalando",
            "Désinstallation en cours",
            "Wird deinstalliert",
            "Desinstalando",
            "Удаление",
            "Disinstallazione in corso",
            "Đang gỡ cài đặt",
            "Mencopot pemasangan",
            "Kaldırılıyor");
        public static string ProgressLayout => Pick(
            "Copying the setup files",
            "설치 파일을 복사하는 중",
            "セットアップ ファイルをコピーしています",
            "正在复制安装文件",
            "正在複製安裝檔案",
            "Copiando los archivos de instalación",
            "Copie des fichiers d'installation",
            "Setupdateien werden kopiert",
            "Copiando os arquivos de instalação",
            "Копирование файлов установки",
            "Copia dei file di installazione",
            "Đang sao chép tệp cài đặt",
            "Menyalin file penyiapan",
            "Kurulum dosyaları kopyalanıyor");
        public static string ProgressPreparing => Pick(
            "Preparing…",
            "준비하는 중…",
            "準備しています…",
            "正在准备…",
            "正在準備…",
            "Preparando…",
            "Préparation…",
            "Wird vorbereitet…",
            "Preparando…",
            "Подготовка…",
            "Preparazione…",
            "Đang chuẩn bị…",
            "Menyiapkan…",
            "Hazırlanıyor…");
        public static string ProgressPreviousVersion => Pick(
            "Removing the previous version…",
            "이전 버전을 제거하는 중…",
            "以前のバージョンを削除しています…",
            "正在删除旧版本…",
            "正在移除舊版本…",
            "Quitando la versión anterior…",
            "Suppression de la version précédente…",
            "Vorherige Version wird entfernt…",
            "Removendo a versão anterior…",
            "Удаление предыдущей версии…",
            "Rimozione della versione precedente…",
            "Đang gỡ phiên bản trước…",
            "Menghapus versi sebelumnya…",
            "Önceki sürüm kaldırılıyor…");
        public static string ProgressCancelling => Pick(
            "Cancelling…",
            "취소하는 중…",
            "キャンセルしています…",
            "正在取消…",
            "正在取消…",
            "Cancelando…",
            "Annulation…",
            "Wird abgebrochen…",
            "Cancelando…",
            "Отмена…",
            "Annullamento…",
            "Đang hủy…",
            "Membatalkan…",
            "İptal ediliyor…");

        public static string SuccessInstall => Pick(
            "Installed",
            "설치됨",
            "インストールしました",
            "已安装",
            "已安裝",
            "Instalado",
            "Installé",
            "Installiert",
            "Instalado",
            "Установлено",
            "Installato",
            "Đã cài đặt",
            "Terpasang",
            "Yüklendi");
        public static string SuccessInstallText => Pick(
            "Android is downloading in the background. Type pixel status in a terminal to follow it.",
            "Android를 백그라운드에서 내려받고 있습니다. 진행 상황은 터미널에서 pixel status를 입력해 확인하세요.",
            "Android をバックグラウンドでダウンロードしています。進行状況はターミナルで pixel status と入力して確認してください。",
            "Android 正在后台下载。在终端中输入 pixel status 可查看进度。",
            "Android 正在背景下載。在終端機中輸入 pixel status 即可查看進度。",
            "Android se está descargando en segundo plano. Escriba pixel status en un terminal para seguir el progreso.",
            "Android se télécharge en arrière-plan. Tapez pixel status dans un terminal pour suivre la progression.",
            "Android wird im Hintergrund heruntergeladen. Geben Sie pixel status in einem Terminal ein, um den Fortschritt zu verfolgen.",
            "O Android está sendo baixado em segundo plano. Digite pixel status em um terminal para acompanhar.",
            "Android скачивается в фоновом режиме. Чтобы следить за ходом, введите pixel status в терминале.",
            "Android viene scaricato in background. Digita pixel status in un terminale per seguire l'avanzamento.",
            "Android đang được tải xuống trong nền. Nhập pixel status trong cửa sổ dòng lệnh để theo dõi.",
            "Android sedang diunduh di latar belakang. Ketik pixel status di terminal untuk memantaunya.",
            "Android arka planda indiriliyor. İlerlemeyi izlemek için bir terminale pixel status yazın.");
        public static string SuccessInstallTextBundledImage => Pick(
            "The Pixel service is running. Type pixel status in a terminal to see your Android.",
            "Pixel 서비스가 실행 중입니다. 내 Android 상태는 터미널에서 pixel status를 입력해 확인하세요.",
            "Pixel サービスが実行中です。Android の状態はターミナルで pixel status と入力して確認してください。",
            "Pixel 服务正在运行。在终端中输入 pixel status 可查看你的 Android。",
            "Pixel 服務正在執行。在終端機中輸入 pixel status 即可查看您的 Android。",
            "El servicio Pixel se está ejecutando. Escriba pixel status en un terminal para ver su Android.",
            "Le service Pixel est en cours d'exécution. Tapez pixel status dans un terminal pour voir votre Android.",
            "Der Pixel-Dienst wird ausgeführt. Geben Sie pixel status in einem Terminal ein, um Ihr Android zu sehen.",
            "O serviço do Pixel está em execução. Digite pixel status em um terminal para ver seu Android.",
            "Служба Pixel запущена. Чтобы увидеть состояние Android, введите pixel status в терминале.",
            "Il servizio Pixel è in esecuzione. Digita pixel status in un terminale per vedere il tuo Android.",
            "Dịch vụ Pixel đang chạy. Nhập pixel status trong cửa sổ dòng lệnh để xem Android của bạn.",
            "Layanan Pixel sedang berjalan. Ketik pixel status di terminal untuk melihat Android Anda.",
            "Pixel hizmeti çalışıyor. Android'inizi görmek için bir terminale pixel status yazın.");
        public static string SuccessRepair => Pick(
            "Repaired",
            "복구됨",
            "修復しました",
            "已修复",
            "已修復",
            "Reparado",
            "Réparé",
            "Repariert",
            "Reparado",
            "Восстановлено",
            "Riparato",
            "Đã sửa chữa",
            "Diperbaiki",
            "Onarıldı");
        public static string SuccessUninstall => Pick(
            "Uninstalled",
            "제거됨",
            "アンインストールしました",
            "已卸载",
            "已解除安裝",
            "Desinstalado",
            "Désinstallé",
            "Deinstalliert",
            "Desinstalado",
            "Удалено",
            "Disinstallato",
            "Đã gỡ cài đặt",
            "Pemasangan dicopot",
            "Kaldırıldı");
        public static string SuccessUninstallText => Pick(
            "Each user's Android data is kept in their profile, under AppData\\Local\\Pixel, until they delete it.",
            "사용자마다 Android 데이터는 직접 지울 때까지 각자의 프로필 아래 AppData\\Local\\Pixel에 남습니다.",
            "各ユーザーの Android データは、本人が削除するまでそのユーザーのプロファイルの AppData\\Local\\Pixel に残ります。",
            "每个用户的 Android 数据会保留在各自的用户配置文件中，位于 AppData\\Local\\Pixel 下，直到用户自行删除。",
            "每位使用者的 Android 資料會保留在其設定檔的 AppData\\Local\\Pixel 下，直到使用者自行刪除。",
            "Los datos de Android de cada usuario se conservan en su perfil, en AppData\\Local\\Pixel, hasta que los elimine.",
            "Les données Android de chaque utilisateur restent dans son profil, sous AppData\\Local\\Pixel, jusqu'à ce qu'il les supprime.",
            "Die Android-Daten jedes Benutzers bleiben in seinem Profil unter AppData\\Local\\Pixel, bis er sie löscht.",
            "Os dados do Android de cada usuário ficam no perfil dele, em AppData\\Local\\Pixel, até que ele os exclua.",
            "Данные Android каждого пользователя остаются в его профиле, в папке AppData\\Local\\Pixel, пока он их не удалит.",
            "I dati di Android di ogni utente restano nel suo profilo, in AppData\\Local\\Pixel, finché non li elimina.",
            "Dữ liệu Android của từng người dùng được giữ trong hồ sơ của họ, tại AppData\\Local\\Pixel, cho đến khi họ xóa.",
            "Data Android setiap pengguna tetap disimpan di profilnya, di AppData\\Local\\Pixel, sampai pengguna menghapusnya.",
            "Her kullanıcının Android verileri, kendisi silene kadar profilinde AppData\\Local\\Pixel altında kalır.");
        public static string SuccessLayout => Pick(
            "Setup files copied",
            "설치 파일 복사됨",
            "セットアップ ファイルをコピーしました",
            "已复制安装文件",
            "已複製安裝檔案",
            "Archivos de instalación copiados",
            "Fichiers d'installation copiés",
            "Setupdateien kopiert",
            "Arquivos de instalação copiados",
            "Файлы установки скопированы",
            "File di installazione copiati",
            "Đã sao chép tệp cài đặt",
            "File penyiapan disalin",
            "Kurulum dosyaları kopyalandı");
        public static string SuccessLayoutText => Pick(
            "The setup files are in {0}.",
            "설치 파일 위치: {0}",
            "セットアップ ファイルの場所: {0}",
            "安装文件位于 {0}。",
            "安裝檔案位於 {0}。",
            "Los archivos de instalación están en {0}.",
            "Les fichiers d'installation se trouvent dans {0}.",
            "Die Setupdateien befinden sich in {0}.",
            "Os arquivos de instalação estão em {0}.",
            "Файлы установки находятся в {0}.",
            "I file di installazione si trovano in {0}.",
            "Các tệp cài đặt nằm trong {0}.",
            "File penyiapan ada di {0}.",
            "Kurulum dosyalarının konumu: {0}");
        public const string CodeInText = "pixel status";

        public static string RestartText => Pick(
            "Restart the computer to finish.",
            "마치려면 컴퓨터를 다시 시작하세요.",
            "完了するには、コンピューターを再起動してください。",
            "请重启电脑以完成。",
            "請重新啟動電腦以完成作業。",
            "Reinicie el equipo para terminar.",
            "Redémarrez l'ordinateur pour terminer.",
            "Starten Sie den Computer neu, um den Vorgang abzuschließen.",
            "Reinicie o computador para concluir.",
            "Чтобы завершить, перезагрузите компьютер.",
            "Riavvia il computer per completare.",
            "Hãy khởi động lại máy tính để hoàn tất.",
            "Mulai ulang komputer untuk menyelesaikan.",
            "Tamamlamak için bilgisayarı yeniden başlatın.");

        // The question before installing when virtualization is off: what was found, one line
        // each, then whether to turn it on (VirtualizationOffer.Question puts them together).
        public static string VirtualizationIntro => Pick(
            "Windows cannot run Android's virtual machine yet. Setup found:",
            "Windows가 아직 Android의 가상 머신을 실행할 수 없습니다. 설치 프로그램이 찾은 것은 다음과 같습니다.",
            "Windows はまだ Android の仮想マシンを実行できません。セットアップで次のことが見つかりました。",
            "Windows 暂时还无法运行 Android 的虚拟机。安装程序发现：",
            "Windows 目前還無法執行 Android 的虛擬機器。安裝程式發現：",
            "Windows aún no puede ejecutar la máquina virtual de Android. La instalación encontró lo siguiente:",
            "Windows ne peut pas encore exécuter la machine virtuelle d'Android. L'installation a trouvé :",
            "Windows kann den virtuellen Computer von Android noch nicht ausführen. Das Setup hat Folgendes gefunden:",
            "O Windows ainda não consegue executar a máquina virtual do Android. A instalação encontrou:",
            "Windows пока не может запустить виртуальную машину Android. Программа установки обнаружила:",
            "Windows non può ancora eseguire la macchina virtuale di Android. L'installazione ha trovato:",
            "Windows chưa thể chạy máy ảo của Android. Trình cài đặt đã tìm thấy:",
            "Windows belum dapat menjalankan mesin virtual Android. Penyiapan menemukan:",
            "Windows henüz Android'in sanal makinesini çalıştıramıyor. Kurulumun bulduğu:");
        public static string VirtualizationFeatureOff => Pick(
            "The Windows feature \"Virtual Machine Platform\" is off.",
            "Windows 기능 \"가상 머신 플랫폼\"이 꺼져 있습니다.",
            "Windows の機能「仮想マシン プラットフォーム」がオフになっています。",
            "Windows 功能“虚拟机平台”已关闭。",
            "Windows 功能「虛擬機器平台」已關閉。",
            "La característica de Windows \"Plataforma de máquina virtual\" está desactivada.",
            "La fonctionnalité Windows « Plateforme de machine virtuelle » est désactivée.",
            "Das Windows-Feature „VM-Plattform“ ist ausgeschaltet.",
            "O recurso do Windows \"Plataforma de Máquina Virtual\" está desativado.",
            "Компонент Windows «Платформа виртуальной машины» выключен.",
            "La funzionalità di Windows \"Piattaforma macchina virtuale\" è disattivata.",
            "Tính năng Windows \"Nền tảng Máy ảo\" đang tắt.",
            "Fitur Windows \"Platform Mesin Virtual\" mati.",
            "\"Sanal Makine Platformu\" Windows özelliği kapalı.");
        public static string VirtualizationLaunchOff => Pick(
            "The boot configuration keeps the hypervisor from starting (hypervisorlaunchtype Off).",
            "부팅 구성이 하이퍼바이저가 시작되지 않게 막고 있습니다(hypervisorlaunchtype Off).",
            "ブート構成でハイパーバイザーが起動しないようになっています (hypervisorlaunchtype Off)。",
            "启动配置阻止了虚拟机监控程序启动（hypervisorlaunchtype Off）。",
            "開機設定阻止了 Hypervisor 啟動（hypervisorlaunchtype Off）。",
            "La configuración de arranque impide que se inicie el hipervisor (hypervisorlaunchtype Off).",
            "La configuration de démarrage empêche l'hyperviseur de démarrer (hypervisorlaunchtype Off).",
            "Die Startkonfiguration verhindert, dass der Hypervisor startet (hypervisorlaunchtype Off).",
            "A configuração de inicialização impede que o hipervisor inicie (hypervisorlaunchtype Off).",
            "Конфигурация загрузки не даёт запуститься гипервизору (hypervisorlaunchtype Off).",
            "La configurazione di avvio impedisce l'avvio dell'hypervisor (hypervisorlaunchtype Off).",
            "Cấu hình khởi động đang ngăn hypervisor khởi chạy (hypervisorlaunchtype Off).",
            "Konfigurasi boot mencegah hypervisor berjalan (hypervisorlaunchtype Off).",
            "Önyükleme yapılandırması hipervizörün başlamasını engelliyor (hypervisorlaunchtype Off).");
        // Setup runs without administrator rights until it installs, and the boot configuration
        // cannot be read without them, so this one says what setup will check.
        public static string VirtualizationLaunchUnread => Pick(
            "The hypervisor is not running, and nothing else setup can read explains it. If the boot configuration keeps it from starting (hypervisorlaunchtype Off), setup sets it to Auto; it checks first and changes nothing else.",
            "하이퍼바이저가 돌지 않으며, 설치 프로그램이 읽을 수 있는 다른 원인은 없습니다. 부팅 구성이 하이퍼바이저를 막고 있으면(hypervisorlaunchtype Off) Auto로 바꿉니다. 먼저 확인하며 다른 것은 바꾸지 않습니다.",
            "ハイパーバイザーが動作しておらず、セットアップが読み取れる他の原因はありません。ブート構成で起動しないようになっている場合 (hypervisorlaunchtype Off)、セットアップは Auto にします。先に確認し、他には何も変更しません。",
            "虚拟机监控程序没有运行，安装程序能读取的其他信息也解释不了原因。如果启动配置阻止了它启动（hypervisorlaunchtype Off），安装程序会将其设为 Auto；会先检查，且不更改其他任何内容。",
            "Hypervisor 沒有執行，安裝程式能讀取的其他項目也無法說明原因。如果開機設定阻止了它啟動（hypervisorlaunchtype Off），安裝程式會將其設為 Auto；會先檢查，且不變更其他任何項目。",
            "El hipervisor no se está ejecutando y nada más que la instalación puede leer lo explica. Si la configuración de arranque impide que se inicie (hypervisorlaunchtype Off), la instalación la establece en Auto; primero lo comprueba y no cambia nada más.",
            "L'hyperviseur ne s'exécute pas, et rien d'autre de ce que l'installation peut lire ne l'explique. Si la configuration de démarrage l'empêche de démarrer (hypervisorlaunchtype Off), l'installation la met à Auto ; elle vérifie d'abord et ne modifie rien d'autre.",
            "Der Hypervisor läuft nicht, und nichts, was das Setup lesen kann, erklärt das. Verhindert die Startkonfiguration seinen Start (hypervisorlaunchtype Off), setzt das Setup sie auf Auto; es prüft das zuerst und ändert sonst nichts.",
            "O hipervisor não está em execução, e nada mais que a instalação consegue ler explica isso. Se a configuração de inicialização impedir que ele inicie (hypervisorlaunchtype Off), a instalação a define como Auto; ela verifica antes e não altera mais nada.",
            "Гипервизор не работает, и ничто другое, что может прочитать программа установки, этого не объясняет. Если конфигурация загрузки не даёт ему запуститься (hypervisorlaunchtype Off), программа установки установит Auto; сначала она это проверит и больше ничего не изменит.",
            "L'hypervisor non è in esecuzione e nient'altro che l'installazione può leggere lo spiega. Se la configurazione di avvio ne impedisce l'avvio (hypervisorlaunchtype Off), l'installazione la imposta su Auto; prima lo verifica e non modifica nient'altro.",
            "Hypervisor không chạy, và không có gì khác mà trình cài đặt đọc được giải thích điều này. Nếu cấu hình khởi động đang ngăn nó khởi chạy (hypervisorlaunchtype Off), trình cài đặt sẽ đặt thành Auto; trình cài đặt kiểm tra trước và không thay đổi gì khác.",
            "Hypervisor tidak berjalan, dan tidak ada hal lain yang dapat dibaca penyiapan yang menjelaskannya. Jika konfigurasi boot mencegahnya berjalan (hypervisorlaunchtype Off), penyiapan menyetelnya ke Auto; penyiapan memeriksanya dulu dan tidak mengubah hal lain.",
            "Hipervizör çalışmıyor ve kurulumun okuyabildiği başka hiçbir şey bunu açıklamıyor. Önyükleme yapılandırması başlamasını engelliyorsa (hypervisorlaunchtype Off), kurulum onu Auto yapar; önce bunu denetler ve başka hiçbir şeyi değiştirmez.");
        public static string VirtualizationAsk => Pick(
            "Turn these on now? Setup changes only what is listed, then recommends restarting the computer. If you choose No, Pixel is installed anyway, and Pixel Settings offers to turn them on later.",
            "지금 켜시겠습니까? 설치 프로그램은 적힌 것만 바꾸고, 그런 다음 컴퓨터를 다시 시작하도록 권합니다. 아니요를 고르면 Pixel는 그대로 설치되며, 나중에 Pixel 설정에서 켤 수 있습니다.",
            "今すぐオンにしますか? セットアップは挙げたものだけを変更し、その後コンピューターの再起動をお勧めします。[いいえ] を選んでも Pixel はインストールされ、後で Pixel の設定からオンにできます。",
            "现在开启这些吗？安装程序只更改列出的项目，然后建议重启电脑。如果选择“否”，仍会安装 Pixel，之后可以在 Pixel 设置中开启。",
            "現在要開啟這些嗎？安裝程式只會變更列出的項目，然後建議重新啟動電腦。如果選擇「否」，仍會安裝 Pixel，之後可以在 Pixel 設定中開啟。",
            "¿Activarlos ahora? La instalación cambia solo lo indicado y después recomienda reiniciar el equipo. Si eliges No, Pixel se instala igualmente, y la configuración de Pixel ofrece activarlos más tarde.",
            "Les activer maintenant ? L'installation ne modifie que ce qui est indiqué, puis recommande de redémarrer l'ordinateur. Si vous choisissez Non, Pixel est installé quand même, et les paramètres de Pixel proposent de les activer plus tard.",
            "Jetzt einschalten? Das Setup ändert nur das Aufgeführte und empfiehlt danach einen Neustart des Computers. Wenn Sie Nein wählen, wird Pixel trotzdem installiert, und die Pixel-Einstellungen bieten später an, sie einzuschalten.",
            "Ativar agora? A instalação altera somente o que está listado e depois recomenda reiniciar o computador. Se você escolher Não, o Pixel é instalado mesmo assim, e as configurações do Pixel oferecem ativá-los depois.",
            "Включить сейчас? Программа установки изменит только перечисленное, а затем порекомендует перезагрузить компьютер. Если выбрать «Нет», Pixel всё равно будет установлен, а настройки Pixel предложат включить это позже.",
            "Attivarli adesso? L'installazione modifica solo ciò che è elencato, poi consiglia di riavviare il computer. Se scegli No, Pixel viene installato comunque, e le impostazioni di Pixel propongono di attivarli più tardi.",
            "Bật ngay bây giờ? Trình cài đặt chỉ thay đổi những gì được liệt kê, sau đó khuyên bạn khởi động lại máy tính. Nếu chọn Không, Pixel vẫn được cài đặt, và Cài đặt Pixel sẽ đề nghị bật chúng sau.",
            "Aktifkan sekarang? Penyiapan hanya mengubah yang tercantum, lalu menyarankan untuk memulai ulang komputer. Jika Anda memilih Tidak, Pixel tetap dipasang, dan Pengaturan Pixel menawarkan untuk mengaktifkannya nanti.",
            "Şimdi açılsın mı? Kurulum yalnızca listelenenleri değiştirir, ardından bilgisayarı yeniden başlatmanızı önerir. Hayır'ı seçerseniz Pixel yine de yüklenir ve Pixel Ayarları bunları daha sonra açmayı önerir.");

        public static string FailureInstall => Pick(
            "Setup did not finish",
            "설치를 마치지 못했습니다",
            "セットアップを完了できませんでした",
            "安装未完成",
            "安裝未完成",
            "La instalación no terminó",
            "L'installation n'a pas abouti",
            "Das Setup wurde nicht abgeschlossen",
            "A instalação não foi concluída",
            "Установка не завершена",
            "L'installazione non è stata completata",
            "Cài đặt chưa hoàn tất",
            "Penyiapan tidak selesai",
            "Kurulum tamamlanmadı");
        public static string FailureUninstall => Pick(
            "Uninstall did not finish",
            "제거를 마치지 못했습니다",
            "アンインストールを完了できませんでした",
            "卸载未完成",
            "解除安裝未完成",
            "La desinstalación no terminó",
            "La désinstallation n'a pas abouti",
            "Die Deinstallation wurde nicht abgeschlossen",
            "A desinstalação não foi concluída",
            "Удаление не завершено",
            "La disinstallazione non è stata completata",
            "Gỡ cài đặt chưa hoàn tất",
            "Pencopotan pemasangan tidak selesai",
            "Kaldırma tamamlanmadı");
        public static string FailureCancelled => Pick(
            "You cancelled setup. It undid what it had done.",
            "설치를 취소했습니다. 그때까지 한 일은 되돌렸습니다.",
            "セットアップをキャンセルしました。それまでに行った変更は元に戻しました。",
            "你已取消安装，安装程序已撤销所做的更改。",
            "您已取消安裝。安裝程式已復原它所做的變更。",
            "Canceló la instalación. Se deshizo lo que se había hecho.",
            "Vous avez annulé l'installation. Ce qu'elle avait fait a été annulé.",
            "Sie haben das Setup abgebrochen. Was es bereits getan hatte, wurde rückgängig gemacht.",
            "Você cancelou a instalação. O que ela já tinha feito foi desfeito.",
            "Вы отменили установку. Уже сделанные изменения отменены.",
            "Hai annullato l'installazione. Quanto era già stato fatto è stato annullato.",
            "Bạn đã hủy cài đặt. Những gì đã thực hiện đã được hoàn tác.",
            "Anda membatalkan penyiapan. Apa yang sudah dilakukan telah dibatalkan.",
            "Kurulumu iptal ettiniz. O ana kadar yapılanlar geri alındı.");
        // The sentence around the log link: what comes before it, the link, and what comes after.
        // A language whose sentence starts with the link has nothing before it.
        public static string FailureLogBefore => Pick(
            "The ",
            "",
            "",
            "请查看",
            "請查看",
            "El ",
            "Le ",
            "Die ",
            "O ",
            "Причина ошибки указана в ",
            "Il ",
            "",
            "",
            "Neyin yanlış gittiğini ");
        public static string FailureLogLink => Pick(
            "log file",
            "로그 파일",
            "ログ ファイル",
            "日志文件",
            "記錄檔",
            "archivo de registro",
            "fichier journal",
            "Protokolldatei",
            "arquivo de log",
            "файле журнала",
            "file di log",
            "Tệp nhật ký",
            "File log",
            "günlük dosyası");
        public static string FailureLogAfter => Pick(
            " says what went wrong.",
            "에서 무엇이 잘못됐는지 볼 수 있습니다.",
            "で、何が問題だったかを確認できます。",
            "了解出了什么问题。",
            "以了解發生了什麼問題。",
            " indica qué salió mal.",
            " indique ce qui s'est mal passé.",
            " zeigt, was schiefgelaufen ist.",
            " informa o que deu errado.",
            ".",
            " indica cosa è andato storto.",
            " cho biết đã xảy ra lỗi gì.",
            " menjelaskan apa yang salah.",
            " gösterir.");

        public static string NewerHeader => Pick(
            "A newer version is installed",
            "더 새 버전이 설치되어 있습니다",
            "新しいバージョンがインストールされています",
            "已安装更新的版本",
            "已安裝較新的版本",
            "Hay una versión más reciente instalada",
            "Une version plus récente est installée",
            "Eine neuere Version ist installiert",
            "Uma versão mais recente está instalada",
            "Установлена более новая версия",
            "È installata una versione più recente",
            "Đã cài đặt phiên bản mới hơn",
            "Versi yang lebih baru sudah terpasang",
            "Daha yeni bir sürüm yüklü");
        public static string NewerText => Pick(
            "A newer 归若的Pixel For Windows is already on this computer, so setup has nothing to do.",
            "이 컴퓨터에 더 새 归若的Pixel For Windows가 이미 있어 설치할 것이 없습니다.",
            "このコンピューターには新しい 归若的Pixel For Windows が既にあるため、セットアップで行うことはありません。",
            "这台电脑上已有更新版本的 归若的Pixel For Windows，安装程序无需再做任何事。",
            "這台電腦上已有較新的 归若的Pixel For Windows，因此安裝程式不需要執行任何動作。",
            "Este equipo ya tiene una versión más reciente de 归若的Pixel For Windows, así que la instalación no tiene nada que hacer.",
            "Une version plus récente de 归若的Pixel For Windows est déjà présente sur cet ordinateur, l'installation n'a donc rien à faire.",
            "Auf diesem Computer ist bereits eine neuere Version von 归若的Pixel For Windows vorhanden, daher hat das Setup nichts zu tun.",
            "Este computador já tem uma versão mais recente do 归若的Pixel For Windows, então a instalação não tem nada a fazer.",
            "На этом компьютере уже есть более новая версия 归若的Pixel For Windows, поэтому установке нечего делать.",
            "Su questo computer è già presente una versione più recente di 归若的Pixel For Windows, quindi l'installazione non ha nulla da fare.",
            "Máy tính này đã có phiên bản 归若的Pixel For Windows mới hơn, nên trình cài đặt không cần làm gì.",
            "Komputer ini sudah memiliki 归若的Pixel For Windows yang lebih baru, jadi penyiapan tidak perlu melakukan apa pun.",
            "Bu bilgisayarda zaten daha yeni bir 归若的Pixel For Windows var, bu yüzden kurulumun yapacağı bir şey yok.");

        public static string HelpHeader => Pick(
            "Setup help",
            "설치 도움말",
            "セットアップのヘルプ",
            "安装程序帮助",
            "安裝程式說明",
            "Ayuda de la instalación",
            "Aide de l'installation",
            "Setup-Hilfe",
            "Ajuda da instalação",
            "Справка по установке",
            "Guida all'installazione",
            "Trợ giúp cài đặt",
            "Bantuan penyiapan",
            "Kurulum yardımı");
        // The switches start each entry at the left, and what one does follows indented by four
        // spaces, on as many lines in every language as in English. The help is set in a
        // fixed-width font, so the columns line up.
        public static string HelpText => Pick(
            "/install | /repair | /uninstall | /layout [folder]\n" +
            "    installs, repairs, uninstalls or copies the setup\n" +
            "    files to a folder.\n" +
            "/passive | /quiet\n" +
            "    shows only progress, or nothing at all.\n" +
            "/norestart\n" +
            "    never restarts the computer.\n" +
            "/log log.txt\n" +
            "    writes a log to the file.\n" +
            "InstallFolder=<folder> DataFolder=<folder>\n" +
            "    sets the program folder and the folder for the\n" +
            "    Android images, settings and logs.",
            "/install | /repair | /uninstall | /layout [폴더]\n" +
            "    설치, 복구, 제거하거나 설치 파일을 폴더에\n" +
            "    복사합니다.\n" +
            "/passive | /quiet\n" +
            "    진행 상황만 보이거나 아무것도 보이지 않습니다.\n" +
            "/norestart\n" +
            "    컴퓨터를 다시 시작하지 않습니다.\n" +
            "/log log.txt\n" +
            "    로그를 파일에 씁니다.\n" +
            "InstallFolder=<폴더> DataFolder=<폴더>\n" +
            "    프로그램 폴더와 Android 이미지, 설정, 로그를\n" +
            "    둘 폴더를 정합니다.",
            "/install | /repair | /uninstall | /layout [フォルダー]\n" +
            "    インストール、修復、アンインストールを行うか、\n" +
            "    セットアップ ファイルをフォルダーにコピーします。\n" +
            "/passive | /quiet\n" +
            "    進行状況だけを表示するか、何も表示しません。\n" +
            "/norestart\n" +
            "    コンピューターを再起動しません。\n" +
            "/log log.txt\n" +
            "    ログをファイルに書き込みます。\n" +
            "InstallFolder=<フォルダー> DataFolder=<フォルダー>\n" +
            "    プログラム フォルダーと、Android のイメージ、\n" +
            "    設定、ログを置くフォルダーを指定します。",
            "/install | /repair | /uninstall | /layout [文件夹]\n" +
            "    安装、修复、卸载，或将安装文件复制到\n" +
            "    文件夹。\n" +
            "/passive | /quiet\n" +
            "    只显示进度，或完全不显示。\n" +
            "/norestart\n" +
            "    从不重启电脑。\n" +
            "/log log.txt\n" +
            "    将日志写入该文件。\n" +
            "InstallFolder=<文件夹> DataFolder=<文件夹>\n" +
            "    设置程序文件夹，以及存放 Android\n" +
            "    镜像、设置和日志的文件夹。",
            "/install | /repair | /uninstall | /layout [資料夾]\n" +
            "    安裝、修復、解除安裝，或將安裝檔案複製到\n" +
            "    資料夾。\n" +
            "/passive | /quiet\n" +
            "    只顯示進度，或完全不顯示。\n" +
            "/norestart\n" +
            "    永不重新啟動電腦。\n" +
            "/log log.txt\n" +
            "    將記錄寫入該檔案。\n" +
            "InstallFolder=<資料夾> DataFolder=<資料夾>\n" +
            "    設定程式資料夾，以及存放 Android 映像、\n" +
            "    設定和記錄的資料夾。",
            "/install | /repair | /uninstall | /layout [carpeta]\n" +
            "    instala, repara, desinstala o copia los archivos\n" +
            "    de instalación en una carpeta.\n" +
            "/passive | /quiet\n" +
            "    muestra solo el progreso, o nada en absoluto.\n" +
            "/norestart\n" +
            "    nunca reinicia el equipo.\n" +
            "/log log.txt\n" +
            "    escribe un registro en el archivo.\n" +
            "InstallFolder=<carpeta> DataFolder=<carpeta>\n" +
            "    establece la carpeta del programa y la carpeta\n" +
            "    de imágenes, configuración y registros de Android.",
            "/install | /repair | /uninstall | /layout [dossier]\n" +
            "    installe, répare, désinstalle ou copie les\n" +
            "    fichiers d'installation dans un dossier.\n" +
            "/passive | /quiet\n" +
            "    n'affiche que la progression, ou rien du tout.\n" +
            "/norestart\n" +
            "    ne redémarre jamais l'ordinateur.\n" +
            "/log log.txt\n" +
            "    écrit un journal dans le fichier.\n" +
            "InstallFolder=<dossier> DataFolder=<dossier>\n" +
            "    définit le dossier du programme et le dossier\n" +
            "    des images, paramètres et journaux d'Android.",
            "/install | /repair | /uninstall | /layout [Ordner]\n" +
            "    installiert, repariert, deinstalliert oder kopiert\n" +
            "    die Setupdateien in einen Ordner.\n" +
            "/passive | /quiet\n" +
            "    zeigt nur den Fortschritt oder gar nichts an.\n" +
            "/norestart\n" +
            "    startet den Computer nie neu.\n" +
            "/log log.txt\n" +
            "    schreibt ein Protokoll in die Datei.\n" +
            "InstallFolder=<Ordner> DataFolder=<Ordner>\n" +
            "    legt den Programmordner und den Ordner für die\n" +
            "    Android-Images, Einstellungen und Protokolle fest.",
            "/install | /repair | /uninstall | /layout [pasta]\n" +
            "    instala, repara, desinstala ou copia os arquivos\n" +
            "    de instalação para uma pasta.\n" +
            "/passive | /quiet\n" +
            "    mostra só o progresso, ou nada.\n" +
            "/norestart\n" +
            "    nunca reinicia o computador.\n" +
            "/log log.txt\n" +
            "    grava um log no arquivo.\n" +
            "InstallFolder=<pasta> DataFolder=<pasta>\n" +
            "    define a pasta do programa e a pasta das\n" +
            "    imagens, configurações e logs do Android.",
            "/install | /repair | /uninstall | /layout [папка]\n" +
            "    устанавливает, восстанавливает, удаляет или\n" +
            "    копирует файлы установки в папку.\n" +
            "/passive | /quiet\n" +
            "    показывает только ход работы или ничего.\n" +
            "/norestart\n" +
            "    никогда не перезагружает компьютер.\n" +
            "/log log.txt\n" +
            "    записывает журнал в файл.\n" +
            "InstallFolder=<папка> DataFolder=<папка>\n" +
            "    задаёт папку программы и папку для образов,\n" +
            "    параметров и журналов Android.",
            "/install | /repair | /uninstall | /layout [cartella]\n" +
            "    installa, ripara, disinstalla o copia i file di\n" +
            "    installazione in una cartella.\n" +
            "/passive | /quiet\n" +
            "    mostra solo l'avanzamento, o niente del tutto.\n" +
            "/norestart\n" +
            "    non riavvia mai il computer.\n" +
            "/log log.txt\n" +
            "    scrive un log nel file.\n" +
            "InstallFolder=<cartella> DataFolder=<cartella>\n" +
            "    imposta la cartella del programma e quella per\n" +
            "    le immagini, le impostazioni e i log di Android.",
            "/install | /repair | /uninstall | /layout [thư mục]\n" +
            "    cài đặt, sửa chữa, gỡ cài đặt hoặc sao chép tệp\n" +
            "    cài đặt vào một thư mục.\n" +
            "/passive | /quiet\n" +
            "    chỉ hiện tiến trình, hoặc không hiện gì cả.\n" +
            "/norestart\n" +
            "    không bao giờ khởi động lại máy tính.\n" +
            "/log log.txt\n" +
            "    ghi nhật ký vào tệp.\n" +
            "InstallFolder=<thư mục> DataFolder=<thư mục>\n" +
            "    đặt thư mục chương trình và thư mục chứa ảnh\n" +
            "    hệ thống, cài đặt và nhật ký của Android.",
            "/install | /repair | /uninstall | /layout [folder]\n" +
            "    memasang, memperbaiki, mencopot, atau menyalin\n" +
            "    file penyiapan ke folder.\n" +
            "/passive | /quiet\n" +
            "    hanya menampilkan progres, atau tidak sama sekali.\n" +
            "/norestart\n" +
            "    tidak pernah memulai ulang komputer.\n" +
            "/log log.txt\n" +
            "    menulis log ke file tersebut.\n" +
            "InstallFolder=<folder> DataFolder=<folder>\n" +
            "    menetapkan folder program dan folder untuk\n" +
            "    image, pengaturan, dan log Android.",
            "/install | /repair | /uninstall | /layout [klasör]\n" +
            "    yükler, onarır, kaldırır veya kurulum\n" +
            "    dosyalarını bir klasöre kopyalar.\n" +
            "/passive | /quiet\n" +
            "    yalnızca ilerlemeyi gösterir ya da hiç göstermez.\n" +
            "/norestart\n" +
            "    bilgisayarı asla yeniden başlatmaz.\n" +
            "/log log.txt\n" +
            "    dosyaya bir günlük yazar.\n" +
            "InstallFolder=<klasör> DataFolder=<klasör>\n" +
            "    program klasörünü ve Android görüntüleri,\n" +
            "    ayarları ve günlükleri için klasörü belirler.");

        public static string InstallButton => Pick(
            "Install",
            "설치",
            "インストール",
            "安装",
            "安裝",
            "Instalar",
            "Installer",
            "Installieren",
            "Instalar",
            "Установить",
            "Installa",
            "Cài đặt",
            "Pasang",
            "Yükle");
        public static string CancelButton => Pick(
            "Cancel",
            "취소",
            "キャンセル",
            "取消",
            "取消",
            "Cancelar",
            "Annuler",
            "Abbrechen",
            "Cancelar",
            "Отмена",
            "Annulla",
            "Hủy",
            "Batal",
            "İptal");
        public static string BackButton => Pick(
            "Back",
            "뒤로",
            "戻る",
            "返回",
            "返回",
            "Atrás",
            "Retour",
            "Zurück",
            "Voltar",
            "Назад",
            "Indietro",
            "Quay lại",
            "Kembali",
            "Geri");
        public static string CloseButton => Pick(
            "Close",
            "닫기",
            "閉じる",
            "关闭",
            "關閉",
            "Cerrar",
            "Fermer",
            "Schließen",
            "Fechar",
            "Закрыть",
            "Chiudi",
            "Đóng",
            "Tutup",
            "Kapat");
        public static string DoneButton => Pick(
            "Done",
            "완료",
            "完了",
            "完成",
            "完成",
            "Listo",
            "Terminé",
            "Fertig",
            "Concluir",
            "Готово",
            "Fine",
            "Xong",
            "Selesai",
            "Bitti");
        public static string OkButton => Pick(
            "OK",
            "확인",
            "OK",
            "确定",
            "確定",
            "Aceptar",
            "OK",
            "OK",
            "OK",
            "ОК",
            "OK",
            "OK",
            "OK",
            "Tamam");
        // The WinUI screens ask their questions with a ContentDialog, whose buttons the
        // screens name themselves; the WPF screens' MessageBox took these words from
        // Windows. They are the words Windows itself uses in each language.
        public static string YesButton => Pick(
            "Yes",
            "예",
            "はい",
            "是",
            "是",
            "Sí",
            "Oui",
            "Ja",
            "Sim",
            "Да",
            "Sì",
            "Có",
            "Ya",
            "Evet");
        public static string NoButton => Pick(
            "No",
            "아니요",
            "いいえ",
            "否",
            "否",
            "No",
            "Non",
            "Nein",
            "Não",
            "Нет",
            "No",
            "Không",
            "Tidak",
            "Hayır");
        public static string RepairButton => Pick(
            "Repair",
            "복구",
            "修復",
            "修复",
            "修復",
            "Reparar",
            "Réparer",
            "Reparieren",
            "Reparar",
            "Восстановить",
            "Ripara",
            "Sửa chữa",
            "Perbaiki",
            "Onar");
        public static string UninstallButton => Pick(
            "Uninstall",
            "제거",
            "アンインストール",
            "卸载",
            "解除安裝",
            "Desinstalar",
            "Désinstaller",
            "Deinstallieren",
            "Desinstalar",
            "Удалить",
            "Disinstalla",
            "Gỡ cài đặt",
            "Copot pemasangan",
            "Kaldır");
        public static string RestartButton => Pick(
            "Restart",
            "다시 시작",
            "再起動",
            "重启",
            "重新啟動",
            "Reiniciar",
            "Redémarrer",
            "Neu starten",
            "Reiniciar",
            "Перезагрузить",
            "Riavvia",
            "Khởi động lại",
            "Mulai ulang",
            "Yeniden başlat");
        public static string Minimize => Pick(
            "Minimize",
            "최소화",
            "最小化",
            "最小化",
            "最小化",
            "Minimizar",
            "Réduire",
            "Minimieren",
            "Minimizar",
            "Свернуть",
            "Riduci a icona",
            "Thu nhỏ",
            "Minimalkan",
            "Simge durumuna küçült");

        public static string ConfirmCancel => Pick(
            "Stop setup?",
            "설치를 멈출까요?",
            "セットアップを中止しますか?",
            "要停止安装吗？",
            "要停止安裝嗎？",
            "¿Desea detener la instalación?",
            "Arrêter l'installation ?",
            "Setup beenden?",
            "Parar a instalação?",
            "Остановить установку?",
            "Interrompere l'installazione?",
            "Dừng cài đặt?",
            "Hentikan penyiapan?",
            "Kurulum durdurulsun mu?");
    }
}
