namespace CyberAus.Trex;

public enum AssessmentStatus { NotStarted, InProgress, Completed, Failed, Cancelled }

public enum ExecutionStatus { NotStarted, InProgress, Completed, Failed, Cancelled }

public enum ToolStatus { Ready, Suggested, Optional, Unknown, Disabled, MissingDependency, Misconfigured }

public enum CoverageStatus { Complete, Partial, None }
