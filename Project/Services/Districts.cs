namespace Project.Services
{
    public static class Districts
    {
        /// <summary>The 25 districts of Ankara: https://www.ankara.gov.tr/ilcelerimiz</summary>
        public static readonly IReadOnlyList<string> Ankara =
        [
            "Akyurt", "Altındağ", "Ayaş", "Bala", "Beypazarı", "Çamlıdere", "Çankaya", "Çubuk", "Elmadağ",
            "Etimesgut", "Evren", "Gölbaşı", "Güdül", "Haymana", "Kahramankazan", "Kalecik", "Keçiören",
            "Kızılcahamam", "Mamak", "Nallıhan", "Polatlı", "Pursaklar", "Sincan", "Şereflikoçhisar", "Yenimahalle"
        ];
    }
}
