using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cervantes.Validation
{
    public interface IDynamicValidation
    {
        object GetPropertyValue(string propertyName);
    }
}
