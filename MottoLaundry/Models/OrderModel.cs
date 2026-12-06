
using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace MottoLaundry.Models
{
    public class OrderModel : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        private void Notify(
            [CallerMemberName] string? property = null)
        {
            PropertyChanged?.Invoke(
                this,
                new PropertyChangedEventArgs(property));
        }

        private string _serviceStatus = "Queued";
        private string _scheduleStatus = "On Schedule";
        private string _progressStage = "Pending";
        private bool _isDispatched;
        private string _notes = "";
        private string _photoPath = "";

        // Issue status
        private string? _issueStatus;

        // Storage details
        private int? _quantityOut;
        private int? _bagQuantity;
        private int? _storageID;
        private string _storageCode = "";

        // Dispatch timestamp
        private DateTime? _dispatchedDate;

        // ==========================================
        // CUSTOMER RECORD - ADD ORDER
        // ==========================================

        public string TrackingNumber { get; set; } = "";

        public string CustomerName { get; set; } = "";

        public string CustomerEmail { get; set; } = "";

        public string ServiceCode { get; set; } = "";

        public string ServiceName { get; set; } = "";

        public double Load { get; set; }

        public int QuantityIn { get; set; }

        public int TurnaroundTime { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // ==========================================
        // DASHBOARD - DISPATCH TIMESTAMP
        // ==========================================

        public DateTime? DispatchedDate
        {
            get => _dispatchedDate;
            set
            {
                _dispatchedDate = value;
                Notify();
            }
        }

        // ==========================================
        // STATUS MONITORING - STORAGE DETAILS
        // ==========================================

        public int? QuantityOut
        {
            get => _quantityOut;
            set
            {
                _quantityOut = value;
                Notify();
            }
        }

        public int? BagQuantity
        {
            get => _bagQuantity;
            set
            {
                _bagQuantity = value;
                Notify();
            }
        }

        public int? StorageID
        {
            get => _storageID;
            set
            {
                _storageID = value;
                Notify();
            }
        }

        public string StorageCode
        {
            get => _storageCode;
            set
            {
                _storageCode = value;
                Notify();
            }
        }

        // ==========================================
        // STATUS MONITORING - ORDER STATUS
        // ==========================================

        public string ServiceStatus
        {
            get => _serviceStatus;
            set
            {
                _serviceStatus = value;
                Notify();
            }
        }

        public string ScheduleStatus
        {
            get => _scheduleStatus;
            set
            {
                _scheduleStatus = value;
                Notify();
            }
        }

        public string ProgressStage
        {
            get => _progressStage;
            set
            {
                _progressStage = value;
                Notify();
            }
        }

        public bool IsDispatched
        {
            get => _isDispatched;
            set
            {
                _isDispatched = value;
                Notify();
            }
        }

        public string Notes
        {
            get => _notes;
            set
            {
                _notes = value;
                Notify();
            }
        }

        public string PhotoPath
        {
            get => _photoPath;
            set
            {
                _photoPath = value;
                Notify();
            }
        }

        // ==========================================
        // ORDER ISSUE AND RESOLUTION
        // ==========================================

        public string? IssueStatus
        {
            get => _issueStatus;
            set
            {
                _issueStatus = value;
                Notify();
            }
        }

        // ==========================================
        // PROGRESS STAGES
        // ==========================================

        public StageProgress Washing { get; }
            = new StageProgress();

        public StageProgress Drying { get; }
            = new StageProgress();

        public StageProgress Folding { get; }
            = new StageProgress();

        public StageProgress Packing { get; }
            = new StageProgress();
    }

    public class StageProgress : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        private void Notify(
            [CallerMemberName] string? property = null)
        {
            PropertyChanged?.Invoke(
                this,
                new PropertyChangedEventArgs(property));
        }

        private string _status = "Not Started";
        private string _employeeNameOrId = "";

        // Stage completion timestamp
        private DateTime? _completedAt;

        public string Status
        {
            get => _status;
            set
            {
                _status = value;
                Notify();
                Notify(nameof(IsCompleted));
            }
        }

        public string EmployeeNameOrId
        {
            get => _employeeNameOrId;
            set
            {
                _employeeNameOrId = value;
                Notify();
            }
        }

        // ==========================================
        // DASHBOARD - STAGE COMPLETION TIMESTAMP
        // ==========================================

        public DateTime? CompletedAt
        {
            get => _completedAt;
            set
            {
                _completedAt = value;
                Notify();
            }
        }

        public bool IsCompleted => Status == "Completed";
    }
}
