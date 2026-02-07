using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;

namespace QueryGetter.Models
{
    public class QueryItem : INotifyPropertyChanged
    {
        private string _name = string.Empty;
        private string _queryText = string.Empty;
        private string _outputFileName = string.Empty;
        private bool _isRunning;
        private string _status = "Ready";
        private int _progressValue;

        // Data Inti: Disimpan ke Settings
        public string Name
        {
            get => _name;
            set { _name = value; OnPropertyChanged(); }
        }

        public string QueryText
        {
            get => _queryText;
            set { _queryText = value; OnPropertyChanged(); }
        }

        public List<ParameterItem> Parameters { get; set; } = new List<ParameterItem>();
        //public Dictionary<string, object> Parameters { get; set; } = new Dictionary<string, object>();

        public string OutputFileName
        {
            get => _outputFileName;
            set { _outputFileName = value; OnPropertyChanged(); }
        }

        // Data Runtime: DIABAIKAN oleh JSON Serializer (Tidak disimpan ke Settings)
        [JsonIgnore]
        public int ProgressValue
        {
            get => _progressValue;
            set { _progressValue = value; OnPropertyChanged(); }
        }

        [JsonIgnore]
        public bool IsRunning
        {
            get => _isRunning;
            set { _isRunning = value; OnPropertyChanged(); }
        }

        [JsonIgnore]
        public string Status
        {
            get => _status;
            set { _status = value; OnPropertyChanged(); }
        }

        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}

#region old code
//using System.Collections.Generic;
//using System.ComponentModel;
//using System.Runtime.CompilerServices;
//using System.Text.Json.Serialization;

//namespace QueryGetter.Models
//{
//    public class QueryItem : INotifyPropertyChanged
//    {
//        private string _name = string.Empty;
//        private string _queryText = string.Empty;
//        private string _outputFileName = string.Empty;
//        private bool _isRunning;
//        private string _status = "Ready";
//        private int _progressValue;


//        public int ProgressValue
//        {
//            get => _progressValue;
//            set { _progressValue = value; OnPropertyChanged(); }
//        }
//        public string Name
//        {
//            get => _name;
//            set { _name = value; OnPropertyChanged(); }
//        }

//        public string QueryText
//        {
//            get => _queryText;
//            set { _queryText = value; OnPropertyChanged(); }
//        }

//        public Dictionary<string, object> Parameters { get; set; } = new Dictionary<string, object>();

//        public string OutputFileName
//        {
//            get => _outputFileName;
//            set { _outputFileName = value; OnPropertyChanged(); }
//        }

//        public bool IsRunning
//        {
//            get => _isRunning;
//            set { _isRunning = value; OnPropertyChanged(); }
//        }

//        public string Status
//        {
//            get => _status;
//            set { _status = value; OnPropertyChanged(); }
//        }

//        public event PropertyChangedEventHandler PropertyChanged;

//        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
//        {
//            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
//        }
//    }
//}
#endregion old code
