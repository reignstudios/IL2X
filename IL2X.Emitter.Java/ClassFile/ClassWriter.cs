namespace IL2X.Emitter.Java.ClassFile;

/// <summary>
/// Writes one class file: the class, its fields and its methods, in the binary form the JVM loads. The
/// emitter writes classes with this and nothing else. No Java source is written and no Java compiler runs.
///
/// A class or an interface is named by its internal name here, with '/' between the parts
/// (<c>java/lang/Object</c>), and a type by its descriptor (<see cref="Descriptors"/>).
/// </summary>
public sealed class ClassWriter
{
	private readonly record struct Field(int Access, int Name, int Descriptor);

	private sealed class Method
	{
		public int Access;
		public int Name;
		public int Descriptor;
		public CodeBuilder? Code;
	}

	private readonly JavaVersion version;
	private readonly int access;
	private readonly string? superName;
	private readonly List<string> interfaces = [];
	private readonly List<Field> fields = [];
	private readonly List<Method> methods = [];

	/// <summary>
	/// A class with these <see cref="Access"/> flags. <paramref name="superName"/> is its base class, which
	/// only <c>java/lang/Object</c> itself does not have; an interface names <c>java/lang/Object</c>.
	/// </summary>
	public ClassWriter(JavaVersion version, int access, string name, string? superName)
	{
		this.version = version;
		this.access = access;
		this.superName = superName;
		Name = name;
	}

	/// <summary>The internal name of the class.</summary>
	public string Name { get; }

	public ConstantPool Constants { get; } = new();

	/// <summary>The name of the source file stack traces show for the methods of the class, when it has one.</summary>
	public string? SourceFile { get; set; }

	public void AddInterface(string name) => interfaces.Add(name);

	public void AddField(int access, string name, string descriptor)
	{
		fields.Add(new Field(access, Constants.Utf8(name), Constants.Utf8(descriptor)));
	}

	/// <summary>A method with code. The code is written with the builder this returns, before <see cref="ToArray"/> is called.</summary>
	public CodeBuilder AddMethod(int access, string name, string descriptor)
	{
		if ((access & (Access.Abstract | Access.Native)) != 0) throw new ArgumentException("an abstract or native method has no code", nameof(access));
		var code = new CodeBuilder(Constants, Name, (access & Access.Static) != 0, name, descriptor, version.HasStackMapFrames);
		methods.Add(new Method { Access = access, Name = Constants.Utf8(name), Descriptor = Constants.Utf8(descriptor), Code = code });
		return code;
	}

	/// <summary>
	/// Throws away what was written of the code of a method and returns a builder to write it anew. What
	/// the first attempt added to the constants of the class stays there.
	/// </summary>
	public CodeBuilder RestartMethod(CodeBuilder code, string name, string descriptor)
	{
		var method = methods.Find(candidate => candidate.Code == code) ?? throw new ArgumentException("the code is not the code of a method of this class", nameof(code));
		method.Code = new CodeBuilder(Constants, Name, (method.Access & Access.Static) != 0, name, descriptor, version.HasStackMapFrames);
		return method.Code;
	}

	/// <summary>A method without code: an abstract method, or one of an interface.</summary>
	public void AddAbstractMethod(int access, string name, string descriptor)
	{
		methods.Add(new Method { Access = access | Access.Abstract, Name = Constants.Utf8(name), Descriptor = Constants.Utf8(descriptor) });
	}

	/// <summary>The class file.</summary>
	public byte[] ToArray()
	{
		if (interfaces.Count > 65535) throw new ClassFileLimitException($"the class {Name} has more than 65535 interfaces");
		if (fields.Count > 65535) throw new ClassFileLimitException($"the class {Name} has more than 65535 fields");
		if (methods.Count > 65535) throw new ClassFileLimitException($"the class {Name} has more than 65535 methods");

		// everything behind the constant pool first: writing it adds the last constants
		var body = new ByteWriter(4096);
		body.U2(access);
		body.U2(Constants.Class(Name));
		body.U2(superName == null ? 0 : Constants.Class(superName));
		body.U2(interfaces.Count);
		foreach (string name in interfaces) body.U2(Constants.Class(name));

		body.U2(fields.Count);
		foreach (var field in fields)
		{
			body.U2(field.Access);
			body.U2(field.Name);
			body.U2(field.Descriptor);
			body.U2(0);
		}

		body.U2(methods.Count);
		foreach (var method in methods)
		{
			body.U2(method.Access);
			body.U2(method.Name);
			body.U2(method.Descriptor);
			if (method.Code == null)
			{
				body.U2(0);
			}
			else
			{
				body.U2(1);
				method.Code.WriteTo(body);
			}
		}

		if (SourceFile == null)
		{
			body.U2(0);
		}
		else
		{
			body.U2(1);
			body.U2(Constants.Utf8("SourceFile"));
			body.U4(2);
			body.U2(Constants.Utf8(SourceFile));
		}

		var file = new ByteWriter(body.Length + 4096);
		file.U4(unchecked((int)0xCAFEBABE));
		file.U2(0);
		file.U2(version.ClassFileVersion);
		Constants.WriteTo(file);
		file.Bytes(body);
		return file.ToArray();
	}
}
