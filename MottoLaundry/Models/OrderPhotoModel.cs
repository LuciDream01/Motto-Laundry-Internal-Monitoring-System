using System;

namespace MottoLaundry.Models
{
    public class OrderPhotoModel
    {
        public int PhotoID { get; set; }

        public int OrderID { get; set; }

        public string PhotoPath { get; set; } = "";

        public DateTime UploadedAt { get; set; }
    }
}