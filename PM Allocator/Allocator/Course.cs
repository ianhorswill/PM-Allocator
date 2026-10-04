namespace PM_Allocator.Allocator
{
    public record Course
    {
        /// <summary>
        /// Name of the course
        /// </summary>
        public readonly string Name;
        /// <summary>
        /// Number of PMs allocated to the course
        /// </summary>
        public readonly int Count;
        /// <summary>
        /// Instructor's bid file for the course.
        /// </summary>
        public readonly string BidFile;
        /// <summary>
        /// Column of the applicant bids that gives the applicant's bid on this course
        /// </summary>
        public readonly string ApplicantBidColumn;
        /// <summary>
        /// Instructor's bids for this course (contents of BidFile).
        /// </summary>
        public readonly List<Dictionary<string, object?>> InstructorBids;

        /// <summary>
        /// Number of bids on students who bid on the class
        /// </summary>
        public int ViableBidCount => ViableBids.Count;

        public List<string> ViableBids = new ();

        /// <summary>
        /// Number of viable bids per allocation PM slot.
        /// </summary>
        public float SafetyMargin => ViableBidCount / (float)Count;

        public Course(string name, int count, string bidFile, string applicantBidColumn, List<Dictionary<string, object?>> instructorBids)
        {
            Name = name;
            Count = count;
            BidFile = bidFile;
            ApplicantBidColumn = applicantBidColumn;
            InstructorBids = instructorBids;
        }
    }
}
