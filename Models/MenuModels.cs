using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace RunPass
{
    public class MenuRoot
    {
        [JsonProperty("Menu")]
        public List<MenuTemplate> ListaMenu { get; set; }
    }

    public class MenuTemplate
    {
        [JsonProperty("MenuName")]
        public string MenuName { get; set; } = string.Empty;

        [JsonProperty("MenuID")]
        public int MenuID { get; set; } = 0;

        [JsonProperty("Course1")]
        public List<int> Course1 { get; set; } = new List<int>();

        [JsonProperty("Course2")]
        public List<int> Course2 { get; set; } = new List<int>();

        [JsonProperty("Course3")]
        public List<int> Course3 { get; set; } = new List<int>();

        [JsonProperty("Course4")]
        public List<int> Course4 { get; set; } = new List<int>();

        [JsonProperty("Course5")]
        public List<int> Course5 { get; set; } = new List<int>();

        [JsonProperty("Course6")]
        public List<int> Course6 { get; set; } = new List<int>();

        [JsonProperty("Course7")]
        public List<int> Course7 { get; set; } = new List<int>();

        [JsonProperty("Course8")]
        public List<int> Course8 { get; set; } = new List<int>();

        [JsonProperty("Course9")]
        public List<int> Course9 { get; set; } = new List<int>();

        [JsonProperty("Course10")]
        public List<int> Course10 { get; set; } = new List<int>();

        [JsonProperty("Course11")]
        public List<int> Course11 { get; set; } = new List<int>();

        [JsonProperty("Course12")]
        public List<int> Course12 { get; set; } = new List<int>();

        [JsonProperty("Course13")]
        public List<int> Course13 { get; set; } = new List<int>();

        [JsonProperty("Course14")]
        public List<int> Course14 { get; set; } = new List<int>();

        [JsonProperty("PreDessert")]
        public List<int> PreDessert { get; set; } = new List<int>();

        [JsonProperty("Dessert")]
        public List<int> Dessert { get; set; } = new List<int>();

        [JsonProperty("Petit-Four")]
        public List<int> PetitFour { get; set; } = new List<int>();

        [JsonIgnore]
        public Dictionary<int, List<int>> AllCourses
        {
            get
            {
                var courses = new Dictionary<int, List<int>>
                {
                    { 1, Course1 },
                    { 2, Course2 },
                    { 3, Course3 },
                    { 4, Course4 },
                    { 5, Course5 },
                    { 6, Course6 },
                    { 7, Course7 },
                    { 8, Course8 },
                    { 9, Course9 },
                    { 10, Course10 },
                    { 11, Course11 },
                    { 12, Course12 },
                    { 13, Course13 },
                    { 14, Course14 },
                    { 15, PreDessert },
                    { 16, Dessert },
                    { 17, PetitFour }
                };

                return courses.Where(c => c.Value != null && c.Value.Any())
                              .ToDictionary(c => c.Key, c => c.Value);
            }
        }
    }
}
